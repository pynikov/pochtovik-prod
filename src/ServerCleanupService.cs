using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Data.Sqlite;
using MimeKit;
using System.Security.Cryptography;

namespace MailArchive;

internal record Entry(long Id,long FolderId,string Folder,string Key,string RawPath,long Size);
internal record TargetFolder(string Path,uint Validity,List<uint> Uids);
public sealed class ServerCleanupService
{
    CancellationToken cancellation;
    IProgress<JobProgress>? notification;
    readonly System.Net.Security.RemoteCertificateValidationCallback? testCertificateValidator;
    public ServerCleanupService(System.Net.Security.RemoteCertificateValidationCallback? testCertificateValidator=null){this.testCertificateValidator=testCertificateValidator;}
    void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    public async Task<int> RunAsync(ArchiveStore store,Account account,IProgress<JobProgress> progress,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();if(Entries(store,account.Id).Count==0)return 0;
        Require(account.Protocol=="IMAP","Удаление после выгрузки доступно для IMAP.");
        cancellation=ct;notification=progress;
        Integrity(store);
        var entries=Entries(store,account.Id);
        var folders=await Prepare(account,entries);
        ct.ThrowIfCancellationRequested();
        return await Apply(store,account,entries,folders);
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
    public string CreateBackup(ArchiveStore original,IProgress<JobProgress> progress,CancellationToken ct)
    {
        var parent=Path.Combine(Directory.GetParent(original.Root)!.FullName,"Резервные копии");
        var name=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N");
        var destination=Path.Combine(parent,name);
        var staging=destination+".partial";
        var archive=Path.Combine(staging,"Архив");
        Directory.CreateDirectory(archive);
        try
        {
            ct.ThrowIfCancellationRequested();
            progress.Report(new("Создание снимка базы…"));
            using(var input=original.Open())
            using(var output=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(archive,"archive.sqlite"),Pooling=false}.ToString()))
            {
                output.Open();
                input.BackupDatabase(output);
            }
            using(var snapshot=new ArchiveStore(archive))
            {
                Integrity(snapshot);
                var paths=ObjectPaths(snapshot);
                int copied=0;
                foreach(var relative in paths)
                {
                    ct.ThrowIfCancellationRequested();
                    var input=VerifiedObjectPath(original,relative);
                    var target=Path.Combine(archive,Path.GetRelativePath(original.Root,input));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(input,target);
                    VerifiedObjectPath(snapshot,relative);
                    progress.Report(new("Копирование оригиналов…",++copied,paths.Count));
                }
                MailboxFiles.RefreshAll(snapshot,ct,progress);
            }
            foreach(var nameToCopy in new[]{"view.json","operations.log"})
            {
                var source=Path.Combine(original.Root,nameToCopy);
                if(File.Exists(source))File.Copy(source,Path.Combine(archive,nameToCopy));
            }
            ct.ThrowIfCancellationRequested();
            Directory.Move(staging,destination);
            return destination;
        }
        catch
        {
            Directory.Delete(staging,true);
            throw;
        }
    }
    string VerifiedObjectPath(ArchiveStore store,string relative)
    {
        var path=Path.GetFullPath(Path.Combine(store.Root,relative));
        Require(path.StartsWith(Path.GetFullPath(Path.Combine(store.Root,"objects"))+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Неверный путь оригинала.");
        Require(Hash(path).Equals(Path.GetFileNameWithoutExtension(path),StringComparison.OrdinalIgnoreCase),"Контрольная сумма оригинала не совпала.");
        return path;
    }
    async Task<List<TargetFolder>> Prepare(Account account,List<Entry> entries)
    {
        var folders=new List<TargetFolder>();int hashVerified=0;
        notification?.Report(new("Сверка серверных UID и размеров"));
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
                    var transfer=new TransferProgress((bytes,total)=>{timeout.CancelAfter(TimeSpan.FromSeconds(90));if(DateTime.UtcNow-last>TimeSpan.FromSeconds(2)){last=DateTime.UtcNow;notification?.Report(new("Сверка серверных оригиналов"));}});
                    int received=0;await ((IImapFolder)folder).GetStreamsAsync(mismatches,async(_,index,uid,stream,ct)=>
                    {
                        var actual=Convert.ToHexString(await SHA256.HashDataAsync(stream,ct)).ToLowerInvariant();var expected=Path.GetFileNameWithoutExtension(local[uid.Id].RawPath);
                        Require(actual==expected,$"Содержимое серверного письма UID {uid.Id} отличается от локального оригинала. Очистка остановлена.");received++;hashVerified++;
                        if(hashVerified%25==0)notification?.Report(new("Сверка серверных оригиналов"));
                    },timeout.Token,transfer);Require(received==mismatches.Count,"Не все серверные оригиналы получены для проверки.");
                }
            }
            folders.Add(new(group.Key,folder.UidValidity,local.Keys.Order().ToList()));await folder.CloseAsync(false,cancellation);
        }
        await client.DisconnectAsync(true,cancellation);
        return folders;
    }
    async Task<int> Apply(ArchiveStore original,Account account,List<Entry> archived,List<TargetFolder> folders)
    {
        var live=Entries(original,account.Id).ToDictionary(e=>(e.Folder,e.Key));
        var allowed=archived.ToDictionary(e=>(e.Folder,e.Key));
        using var client=await Connect(account);
        int removed=0;
        foreach(var target in folders)
        {
            cancellation.ThrowIfCancellationRequested();var folder=await client.GetFolderAsync(target.Path,cancellation);await folder.OpenAsync(FolderAccess.ReadWrite,cancellation);Require(folder.UidValidity==target.Validity,"UIDVALIDITY изменился: очистка остановлена.");
            var present=(await folder.SearchAsync(SearchQuery.All,cancellation)).Select(u=>u.Id).ToHashSet();var candidates=target.Uids.Where(present.Contains).Select(id=>new UniqueId(id)).ToList();
            foreach(var chunk in candidates.Chunk(100))
            {
                cancellation.ThrowIfCancellationRequested();
                foreach(var uid in chunk)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var key=(target.Path,$"imap:{target.Validity}:{uid.Id}");
                    Require(allowed.TryGetValue(key,out var saved)&&live.TryGetValue(key,out var current)&&saved.RawPath==current.RawPath,"Не подтверждена локальная запись для UID.");
                    var path=VerifiedObjectPath(original,allowed[key].RawPath);
                    using var message=MimeMessage.Load(path);
                    ValidateMime(message.Body);
                }
                notification?.Report(new("Удаление проверенных писем с сервера"));
                await folder.AddFlagsAsync(chunk,MessageFlags.Deleted,true,cancellation);await folder.ExpungeAsync(chunk,cancellation);removed+=chunk.Length;
                original.Log($"Очистка {account.Name}, {target.Path}: удалено {chunk.Length} проверенных писем.");
            }
            var remaining=await folder.SearchAsync(SearchQuery.All,cancellation);Require(!remaining.Any(u=>target.Uids.Contains(u.Id)),"Часть целевых UID осталась на сервере.");await folder.CloseAsync(false,cancellation);
        }
        await client.DisconnectAsync(true,cancellation);Integrity(original);
        notification?.Report(new("Проверка архива после синхронизации"));
        await new SyncService(original,testCertificateValidator).Run(account,new SilentProgress(),cancellation);
        var after=Entries(original,account.Id).ToDictionary(e=>(e.Folder,e.Key));foreach(var entry in archived)Require(after.TryGetValue((entry.Folder,entry.Key),out var retained)&&retained.RawPath==entry.RawPath,"После синхронизации потеряна локальная запись.");Integrity(original);
        return removed;
    }
    sealed class SilentProgress:IProgress<JobProgress>{public void Report(JobProgress value){}}
    sealed class TransferProgress(Action<long,long> report):ITransferProgress{public void Report(long bytes,long total)=>report(bytes,total);public void Report(long bytes)=>report(bytes,0);}
}
