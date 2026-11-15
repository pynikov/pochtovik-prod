using System.Text.Json;

namespace MailArchive;

internal static class SyncCommand
{
    public static void BuildMailboxFiles(string root,string reportPath)
    {
        try
        {
            using var store=new ArchiveStore(root);MailboxFiles.RefreshAll(store);var boxes=new List<object>();long total=0,originals=0;
            foreach(var account in store.Accounts())
            {
                using var db=new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=MailboxFiles.FilePath(store,account.Id),Pooling=false}.ToString());db.Open();using var command=db.CreateCommand();command.CommandText="PRAGMA integrity_check";if((string)command.ExecuteScalar()! !="ok")throw new InvalidDataException("Нарушена целостность файла ящика.");
                command.CommandText="SELECT COUNT(*) FROM messages";var count=(long)command.ExecuteScalar()!;total+=count;
                command.CommandText="SELECT sha256,content FROM originals";long files=0;using(var reader=command.ExecuteReader()){while(reader.Read()){using var content=reader.GetStream(1);var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content)).ToLowerInvariant();if(hash!=reader.GetString(0))throw new InvalidDataException("Оригинал в файле ящика не прошёл проверку.");files++;}}originals+=files;
                command.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";command.ExecuteNonQuery();boxes.Add(new{account.Id,Messages=count,Originals=files,File=MailboxFiles.FilePath(store,account.Id)});
            }
            File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="completed",Messages=total,Originals=originals,Mailboxes=boxes},new JsonSerializerOptions{WriteIndented=true}));
        }catch(Exception ex){File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="failed",Error=ex.Message}));}
    }
    public static void Inventory(string configPath,string reportPath)
    {
        try
        {
            var account=JsonSerializer.Deserialize<Account>(File.ReadAllText(configPath))!;using var client=new MailKit.Net.Imap.ImapClient();client.Connect(account.Host,account.Port,MailKit.Security.SecureSocketOptions.SslOnConnect);client.Authenticate(account.Login,account.Password);
            var folders=new Dictionary<string,int>();foreach(var ns in client.PersonalNamespaces)foreach(var folder in client.GetFolders(ns,MailKit.StatusItems.Count,false))if(!folder.Attributes.HasFlag(MailKit.FolderAttributes.NoSelect))folders[folder.FullName]=folder.Count;
            client.Disconnect(true);File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="completed",TotalMessages=folders.Values.Sum(),FolderCount=folders.Count,Folders=folders},new JsonSerializerOptions{WriteIndented=true}));
        }
        catch(Exception ex){File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="failed",Type=ex.GetType().Name,Error=ex.Message}));}
    }
    public static void Inspect(string root,string reportPath)
    {
        try
        {
            using var store=new ArchiveStore(root);using var db=store.Open();using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA integrity_check";var integrity=(string)cmd.ExecuteScalar()!;
            cmd.CommandText="SELECT COUNT(*) FROM messages";var count=(long)cmd.ExecuteScalar()!;cmd.CommandText="SELECT COUNT(*) FROM messages WHERE has_attachments=1";var attachments=(long)cmd.ExecuteScalar()!;
            cmd.CommandText="SELECT raw_path FROM messages UNION SELECT raw_path FROM source_files";int missing=0;using(var reader=cmd.ExecuteReader()){while(reader.Read())if(!File.Exists(Path.Combine(root,reader.GetString(0))))missing++;}
            var checks=new Dictionary<string,bool>();var rows=store.Search(new(null,null,"","","",false,null,null),0);if(rows.Rows.Count>0){var detail=store.Detail(rows.Rows[0].Id);checks["SenderFilter"]=store.Search(new(null,null,"",detail.Sender,"",false,null,null),0).Count>0;checks["SubjectFilter"]=store.Search(new(null,null,"","",detail.Subject,false,null,null),0).Count>0;var token=System.Text.RegularExpressions.Regex.Matches(detail.Subject+" "+detail.Body,@"[\p{L}\p{N}]{4,}").FirstOrDefault()?.Value;if(token!=null)checks["FullTextSearch"]=store.Search(new(null,null,token,"","",false,null,null),0).Count>0;}
            cmd.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";cmd.ExecuteNonQuery();checks["FullTextIndexIntegrity"]=true;
            File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="completed",Messages=count,WithAttachments=attachments,FolderCount=store.Folders().Count,Integrity=integrity,MissingOriginals=missing,Checks=checks},new JsonSerializerOptions{WriteIndented=true}));
        }catch(Exception ex){File.WriteAllText(reportPath,JsonSerializer.Serialize(new{Status="failed",Type=ex.GetType().Name,Error=ex.Message}));}
    }
    public static void Run(string root,string configPath,string progressPath)
    {
        var gate=new object();var last=DateTime.MinValue;Account? account=null;
        void Write(object value){lock(gate)File.WriteAllText(progressPath,JsonSerializer.Serialize(value,new JsonSerializerOptions{WriteIndented=true}));}
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(progressPath)!);
            using var store=new ArchiveStore(root);
            var config=JsonSerializer.Deserialize<Account>(File.ReadAllText(configPath))??throw new InvalidDataException("Пустые настройки ящика.");
            var existing=store.Accounts().FirstOrDefault(a=>a.Host.Equals(config.Host,StringComparison.OrdinalIgnoreCase)&&a.Login.Equals(config.Login,StringComparison.OrdinalIgnoreCase)&&a.Protocol==config.Protocol);
            var id=store.SaveAccount(config with{Id=existing?.Id??0});account=store.Accounts().Single(a=>a.Id==id);
            var progress=new InlineProgress(value=>{lock(gate){if(DateTime.UtcNow-last<TimeSpan.FromSeconds(1))return;last=DateTime.UtcNow;Write(new{Status="running",value.Text,value.Done,value.Total,AccountId=id,Updated=DateTimeOffset.Now});}});
            Write(new{Status="connecting",AccountId=id,Updated=DateTimeOffset.Now});
            var result=new SyncService(store).Run(account,progress,CancellationToken.None).GetAwaiter().GetResult();
            File.WriteAllText(Path.Combine(root,"view.json"),JsonSerializer.Serialize(new{Mode=0,Account=id}));
            var folders=store.Folders().Where(f=>f.AccountId==id).Select(f=>new{f.Path,f.Count}).ToArray();
            Write(new{Status=result.Errors==0?"completed":"completed-with-errors",result.Added,result.Skipped,result.Errors,Messages=folders.Sum(f=>f.Count),Folders=folders,Updated=DateTimeOffset.Now});
            Environment.ExitCode=result.Errors==0?0:2;
        }
        catch(Exception ex)
        {
            var message=ex.Message;
            if(account!=null){try{var secret=account.Password;if(secret.Length>0)message=message.Replace(secret,"[скрыто]",StringComparison.Ordinal);}catch{}}
            Write(new{Status="failed",Error=message,Type=ex.GetType().Name,Updated=DateTimeOffset.Now});Environment.ExitCode=1;
        }
    }
    sealed class InlineProgress(Action<JobProgress> callback):IProgress<JobProgress>{public void Report(JobProgress value)=>callback(value);}
}
