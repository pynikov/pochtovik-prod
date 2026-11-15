using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Data.Sqlite;
using MimeKit;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MailArchive;

internal record Entry(long Id,long FolderId,string Folder,string Key,string RawPath,long Size);
internal record TargetFolder(string Path,uint Validity,List<uint> Uids);
internal record Plan(string SourceRoot,string BackupRoot,string Login,long AccountId,int ArchivedMessages,int VerifiedObjects,int VerifiedMimeMessages,List<TargetFolder> Folders,int UnarchivedServerMessages);
public sealed class ServerCleanupService
{
    readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    string report="";
    CancellationToken cancellation;
    IProgress<JobProgress>? notification;
    readonly System.Net.Security.RemoteCertificateValidationCallback? testCertificateValidator;
    public ServerCleanupService(System.Net.Security.RemoteCertificateValidationCallback? testCertificateValidator=null){this.testCertificateValidator=testCertificateValidator;}
    void Write(object value)
    {
        File.WriteAllText(report,JsonSerializer.Serialize(value,Json));using var document=JsonDocument.Parse(JsonSerializer.Serialize(value));var root=document.RootElement;var status=root.GetProperty("Status").GetString();
        var text=status switch{"snapshot"=>"Снимок базы перед очисткой","verifying-backup"=>"Проверка резервной копии","checking-server-uids-and-sizes"=>"Сверка серверных UID","checking-server-content-hash"=>"Сверка оригиналов с сервером","prepared"=>"Локальные копии подтверждены","deleting-verified-server-uids"=>"Удаление сохранённых писем с сервера","verifying-resync-preserves-local-archive"=>"Проверка сохранности после синхронизации","completed"=>"Очистка сервера завершена",_=>status??"Проверка"};notification?.Report(new(text));
    }
    void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    public async Task<int> RunAsync(ArchiveStore store,Account account,IProgress<JobProgress> progress,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();if(Entries(store,account.Id).Count==0)return 0;
        Require(account.Protocol=="IMAP","Удаление после выгрузки доступно для IMAP.");
        cancellation=ct;notification=progress;
        var backup=Path.Combine(Directory.GetParent(store.Root)!.FullName,"Резервные копии",DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(backup);report=Path.Combine(backup,"operation.json");
        await Prepare(store.Root,backup,account.Login);ct.ThrowIfCancellationRequested();await Apply(backup);
        using var result=JsonDocument.Parse(File.ReadAllText(report));return result.RootElement.GetProperty("RemovedFromServer").GetInt32();
    }
    List<Entry> Entries(ArchiveStore store,long account)
    {
        using var db=store.Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT m.id,m.folder_id,f.path,m.source_key,m.raw_path FROM messages m JOIN folders f ON f.id=m.folder_id WHERE m.account_id=$a";cmd.Parameters.AddWithValue("$a",account);using var reader=cmd.ExecuteReader();var result=new List<Entry>();
        while(reader.Read()){var path=reader.GetString(4);var full=Path.Combine(store.Root,path);Require(File.Exists(full),"Не найден локальный оригинал письма.");result.Add(new(reader.GetInt64(0),reader.GetInt64(1),reader.GetString(2),reader.GetString(3),path,new FileInfo(full).Length));}return result;
    }
    void Integrity(ArchiveStore store)
    {
        using var db=store.Open();using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA integrity_check";Require((string)cmd.ExecuteScalar()! =="ok","Нарушена целостность SQLite.");cmd.CommandText="PRAGMA foreign_key_check";using(var reader=cmd.ExecuteReader())Require(!reader.Read(),"Нарушены связи базы.");cmd.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";cmd.ExecuteNonQuery();
    }
    List<string> ObjectPaths(ArchiveStore store)
    {
        using var db=store.Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT raw_path FROM messages UNION SELECT raw_path FROM source_files";using var reader=cmd.ExecuteReader();var paths=new List<string>();while(reader.Read())paths.Add(reader.GetString(0));return paths;
    }
    void ValidateMime(MimeEntity? entity)
    {
        if(entity is Multipart multipart)foreach(var part in multipart)ValidateMime(part);
        else if(entity is MessagePart embedded)ValidateMime(embedded.Message?.Body);
        else if(entity is MimePart part){part.Content?.DecodeTo(Stream.Null);}
    }
    string Hash(string file){using var input=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();}
    async Task<ImapClient> Connect(Account account)
    {
        Require(account.Protocol=="IMAP","Очистка разрешена только для IMAP.");var client=new ImapClient{Timeout=120000,SslProtocols=System.Security.Authentication.SslProtocols.Tls12|System.Security.Authentication.SslProtocols.Tls13};
        try{if(testCertificateValidator!=null)client.ServerCertificateValidationCallback=testCertificateValidator;await client.ConnectAsync(account.Host,account.Port,account.Security=="STARTTLS"?SecureSocketOptions.StartTls:SecureSocketOptions.SslOnConnect,cancellation);await client.AuthenticateAsync(account.Login,account.Password,cancellation);Require(client.Capabilities.HasFlag(ImapCapabilities.UidPlus),"Нет UIDPLUS: точечное удаление не выполняется.");return client;}
        catch{client.Dispose();throw;}
    }
    async Task Prepare(string source,string backup,string login)
    {
        Require(!File.Exists(Path.Combine(backup,"cleanup-plan.json")),"Готовый план уже существует: перезапись запрещена.");Directory.CreateDirectory(backup);
        var backupArchive=Path.Combine(backup,"Архив");Directory.CreateDirectory(backupArchive);
        Write(new{Status="snapshot",Time=DateTimeOffset.Now});
        using var original=new ArchiveStore(source);
        if(!File.Exists(Path.Combine(backupArchive,"archive.sqlite")))using(var input=original.Open())using(var output=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(backupArchive,"archive.sqlite")}.ToString())){output.Open();input.BackupDatabase(output);}
        using var snapshot=new ArchiveStore(backupArchive);Integrity(snapshot);
        var account=snapshot.Accounts().Single(a=>a.Login.Equals(login,StringComparison.OrdinalIgnoreCase));
        var paths=ObjectPaths(snapshot);int objects=0,mime=0;
        foreach(var relative in paths)
        {
            cancellation.ThrowIfCancellationRequested();
            var input=Path.GetFullPath(Path.Combine(source,relative));Require(input.StartsWith(Path.GetFullPath(Path.Combine(source,"objects"))+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Неверный путь оригинала.");
            var expected=Path.GetFileNameWithoutExtension(input);Require(Hash(input).Equals(expected,StringComparison.OrdinalIgnoreCase),"Контрольная сумма оригинала не совпала.");
            var destination=Path.Combine(backupArchive,relative);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);if(!File.Exists(destination))File.Copy(input,destination,false);using(var file=new FileStream(destination,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))file.Flush(true);Require(Hash(destination)==expected,"Контрольная сумма резервной копии не совпала.");
            if(Path.GetExtension(destination).Equals(".eml",StringComparison.OrdinalIgnoreCase)){using var message=MimeMessage.Load(destination);ValidateMime(message.Body);mime++;}
            objects++;if(objects%50==0)Write(new{Status="verifying-backup",Verified=objects,Total=paths.Count,Time=DateTimeOffset.Now});
        }
        var entries=Entries(snapshot,account.Id);Require(entries.Count>0,"В архиве нет писем выбранного ящика.");
        MailboxFiles.RefreshAll(snapshot,cancellation,notification);
        foreach(var database in new[]{snapshot,original}){using var db=database.Open();using var flush=db.CreateCommand();flush.CommandText="PRAGMA synchronous=FULL; PRAGMA wal_checkpoint(FULL)";flush.ExecuteNonQuery();}
        var folders=new List<TargetFolder>();int unarchived=0,hashVerified=0;
        Write(new{Status="checking-server-uids-and-sizes",Archived=entries.Count,Time=DateTimeOffset.Now});
        using var client=await Connect(account);
        foreach(var group in entries.Where(e=>e.Key.StartsWith("imap:",StringComparison.Ordinal)).GroupBy(e=>e.Folder))
        {
            cancellation.ThrowIfCancellationRequested();var folder=await client.GetFolderAsync(group.Key,cancellation);await folder.OpenAsync(FolderAccess.ReadOnly,cancellation);var present=await folder.SearchAsync(SearchQuery.All,cancellation);var presentIds=present.Select(u=>u.Id).ToHashSet();var local=new Dictionary<uint,Entry>();
            foreach(var entry in group){var parts=entry.Key.Split(':');if(parts.Length!=3||!uint.TryParse(parts[1],out var validity)||!uint.TryParse(parts[2],out var uid)||validity!=folder.UidValidity)continue;if(presentIds.Contains(uid))local.Add(uid,entry);}
            foreach(var chunk in local.Keys.Select(id=>new UniqueId(id)).Chunk(50))
            {
                var summaries=await folder.FetchAsync(chunk,MessageSummaryItems.UniqueId|MessageSummaryItems.Size,cancellation);
                Require(summaries.Count==chunk.Length,"Не получены метаданные всех целевых писем.");
                var mismatches=new List<UniqueId>();foreach(var item in summaries)
                {
                    var entry=local[item.UniqueId.Id];
                    if(!item.Size.HasValue||item.Size.Value!=entry.Size)mismatches.Add(item.UniqueId);
                }
                if(mismatches.Count>0)
                {
                    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation);timeout.CancelAfter(TimeSpan.FromSeconds(90));var last=DateTime.MinValue;
                    var transfer=new TransferProgress((bytes,total)=>{timeout.CancelAfter(TimeSpan.FromSeconds(90));if(DateTime.UtcNow-last>TimeSpan.FromSeconds(2)){last=DateTime.UtcNow;Write(new{Status="checking-server-content-hash",HashVerified=hashVerified,Archived=entries.Count,BatchBytes=bytes,BatchTotal=total,Time=DateTimeOffset.Now});}});
                    int received=0;await ((IImapFolder)folder).GetStreamsAsync(mismatches,async(_,index,uid,stream,ct)=>
                    {
                        var actual=Convert.ToHexString(await SHA256.HashDataAsync(stream,ct)).ToLowerInvariant();var expected=Path.GetFileNameWithoutExtension(local[uid.Id].RawPath);
                        Require(actual==expected,$"Содержимое серверного письма UID {uid.Id} отличается от локального оригинала. Очистка остановлена.");received++;hashVerified++;
                        if(hashVerified%25==0)Write(new{Status="checking-server-content-hash",HashVerified=hashVerified,Archived=entries.Count,Time=DateTimeOffset.Now});
                    },timeout.Token,transfer);Require(received==mismatches.Count,"Не все серверные оригиналы получены для проверки.");
                }
            }
            folders.Add(new(group.Key,folder.UidValidity,local.Keys.Order().ToList()));unarchived+=presentIds.Count-local.Count;await folder.CloseAsync(false,cancellation);
        }
        await client.DisconnectAsync(true,cancellation);
        var plan=new Plan(source,backupArchive,account.Login,account.Id,entries.Count,objects,mime,folders,unarchived);File.WriteAllText(Path.Combine(backup,"cleanup-plan.json"),JsonSerializer.Serialize(plan,Json));
        Write(new{Status="prepared",ArchivedMessages=entries.Count,VerifiedObjects=objects,VerifiedMimeMessages=mime,ServerTargets=folders.Sum(f=>f.Uids.Count),UnarchivedMessages=unarchived,Backup=backupArchive,Time=DateTimeOffset.Now});
    }
    async Task Apply(string backup)
    {
        var plan=JsonSerializer.Deserialize<Plan>(File.ReadAllText(Path.Combine(backup,"cleanup-plan.json")))!;
        using var snapshot=new ArchiveStore(plan.BackupRoot);Integrity(snapshot);using var original=new ArchiveStore(plan.SourceRoot);Integrity(original);
        var archived=Entries(snapshot,plan.AccountId);var live=Entries(original,plan.AccountId).ToDictionary(e=>(e.Folder,e.Key));
        Require(Path.GetFullPath(plan.BackupRoot)==Path.GetFullPath(Path.Combine(backup,"Архив")),"Неверная папка резервной копии.");
        var allowed=archived.Select(e=>(e.Folder,e.Key)).ToHashSet();foreach(var target in plan.Folders)foreach(var uid in target.Uids)Require(allowed.Contains((target.Path,$"imap:{target.Validity}:{uid}")),"План содержит UID без локальной копии.");
        foreach(var entry in archived){Require(live.TryGetValue((entry.Folder,entry.Key),out var now)&&now.RawPath==entry.RawPath,"Письмо отсутствует в работающем архиве.");Require(Hash(Path.Combine(original.Root,entry.RawPath))==Hash(Path.Combine(snapshot.Root,entry.RawPath)),"Оригинал и резервная копия различаются.");}
        var account=snapshot.Accounts().Single(a=>a.Id==plan.AccountId);using var client=await Connect(account);int removed=0;var results=new List<object>();
        foreach(var target in plan.Folders)
        {
            cancellation.ThrowIfCancellationRequested();var folder=await client.GetFolderAsync(target.Path,cancellation);await folder.OpenAsync(FolderAccess.ReadWrite,cancellation);Require(folder.UidValidity==target.Validity,"UIDVALIDITY изменился: очистка остановлена.");
            var present=(await folder.SearchAsync(SearchQuery.All,cancellation)).Select(u=>u.Id).ToHashSet();var candidates=target.Uids.Where(present.Contains).Select(id=>new UniqueId(id)).ToList();
            foreach(var chunk in candidates.Chunk(100))
            {
                cancellation.ThrowIfCancellationRequested();
                Write(new{Status="deleting-verified-server-uids",Removed=removed,Targets=plan.Folders.Sum(f=>f.Uids.Count),Time=DateTimeOffset.Now});
                await folder.AddFlagsAsync(chunk,MessageFlags.Deleted,true,cancellation);await folder.ExpungeAsync(chunk,cancellation);removed+=chunk.Length;
                File.WriteAllText(Path.Combine(backup,"cleanup-journal.json"),JsonSerializer.Serialize(new{Removed=removed,Folder=target.Path,LastBatch=chunk.Select(u=>u.Id),Time=DateTimeOffset.Now},Json));
            }
            var remaining=await folder.SearchAsync(SearchQuery.All,cancellation);Require(!remaining.Any(u=>target.Uids.Contains(u.Id)),"Часть целевых UID осталась на сервере.");results.Add(new{Folder=target.Path,Removed=candidates.Count,Remaining=remaining.Count});await folder.CloseAsync(false,cancellation);
        }
        await client.DisconnectAsync(true,cancellation);Integrity(original);Require(Entries(original,plan.AccountId).Count>=plan.ArchivedMessages,"Изменилось количество локальных писем.");Integrity(snapshot);
        Write(new{Status="verifying-resync-preserves-local-archive",RemovedFromServer=removed,Time=DateTimeOffset.Now});
        var resync=await new SyncService(original,testCertificateValidator).Run(account,new SilentProgress(),cancellation);
        var after=Entries(original,plan.AccountId).ToDictionary(e=>(e.Folder,e.Key));foreach(var entry in archived)Require(after.TryGetValue((entry.Folder,entry.Key),out var retained)&&retained.RawPath==entry.RawPath,"После синхронизации потеряна локальная запись.");Integrity(original);
        Write(new{Status="completed",RemovedFromServer=removed,LocalMessages=after.Count,ResyncAdded=resync.Added,ResyncErrors=resync.Errors,AllOriginalLocalEntriesRetained=true,VerifiedBackup=plan.BackupRoot,Results=results,Time=DateTimeOffset.Now});
    }
    sealed class SilentProgress:IProgress<JobProgress>{public void Report(JobProgress value){}}
    sealed class TransferProgress(Action<long,long> report):ITransferProgress{public void Report(long bytes,long total)=>report(bytes,total);public void Report(long bytes)=>report(bytes,0);}
}
