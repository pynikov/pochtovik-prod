using Microsoft.Data.Sqlite;
using MimeKit;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MailArchive;

public sealed partial class ArchiveStore : IDisposable
{
    public string Root { get; }
    public string DatabasePath => Path.Combine(Root, "archive.sqlite");
    public ArchiveStore(string root)
    {
        Root = root; Directory.CreateDirectory(root); Directory.CreateDirectory(Path.Combine(root, "objects")); Directory.CreateDirectory(Path.Combine(root, "staging"));
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
        PRAGMA journal_mode=WAL;
        CREATE TABLE IF NOT EXISTS accounts(id INTEGER PRIMARY KEY, name TEXT NOT NULL, protocol TEXT NOT NULL, host TEXT NOT NULL, port INTEGER NOT NULL, security TEXT NOT NULL, login TEXT NOT NULL, secret TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS folders(id INTEGER PRIMARY KEY, account_id INTEGER NOT NULL REFERENCES accounts(id), path TEXT NOT NULL, separator TEXT NOT NULL, UNIQUE(account_id,path));
        CREATE TABLE IF NOT EXISTS messages(id INTEGER PRIMARY KEY, account_id INTEGER NOT NULL REFERENCES accounts(id), folder_id INTEGER NOT NULL REFERENCES folders(id), source_key TEXT NOT NULL, sender TEXT NOT NULL, recipients TEXT NOT NULL, subject TEXT NOT NULL, date INTEGER NOT NULL, body TEXT NOT NULL, raw_path TEXT NOT NULL, attachments TEXT NOT NULL, has_attachments INTEGER NOT NULL, UNIQUE(folder_id,source_key));
        CREATE TABLE IF NOT EXISTS source_files(folder_id INTEGER NOT NULL REFERENCES folders(id),source_key TEXT NOT NULL,raw_path TEXT NOT NULL,PRIMARY KEY(folder_id,source_key));
        CREATE TABLE IF NOT EXISTS message_locations(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,folder_id INTEGER NOT NULL REFERENCES folders(id),previous_folder_id INTEGER);
        CREATE TABLE IF NOT EXISTS message_states(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,is_read INTEGER NOT NULL CHECK(is_read IN(0,1)));
        CREATE TRIGGER IF NOT EXISTS revision_state_insert AFTER INSERT ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_state_update AFTER UPDATE ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_state_delete AFTER DELETE ON message_states BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE INDEX IF NOT EXISTS ix_locations_folder ON message_locations(folder_id);
        CREATE TABLE IF NOT EXISTS account_revisions(account_id INTEGER PRIMARY KEY REFERENCES accounts(id) ON DELETE CASCADE,revision INTEGER NOT NULL);
        CREATE TRIGGER IF NOT EXISTS revision_message_insert AFTER INSERT ON messages BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;
        CREATE TRIGGER IF NOT EXISTS revision_message_delete AFTER DELETE ON messages BEGIN INSERT INTO account_revisions VALUES(old.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;
        CREATE TRIGGER IF NOT EXISTS revision_location_insert AFTER INSERT ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;
        CREATE TRIGGER IF NOT EXISTS revision_location_update AFTER UPDATE ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;
        CREATE TRIGGER IF NOT EXISTS revision_location_delete AFTER DELETE ON message_locations BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1; END;
        CREATE INDEX IF NOT EXISTS ix_messages_date ON messages(date DESC,id DESC);
        CREATE INDEX IF NOT EXISTS ix_messages_account_date ON messages(account_id,date DESC,id DESC);
        CREATE INDEX IF NOT EXISTS ix_messages_folder_date ON messages(folder_id,date DESC,id DESC);
        CREATE INDEX IF NOT EXISTS ix_messages_attachment ON messages(has_attachments,date DESC);
        CREATE VIRTUAL TABLE IF NOT EXISTS mail_fts USING fts5(subject,sender,recipients,body,content='messages',content_rowid='id',tokenize='unicode61 remove_diacritics 2',prefix='2 3 4');
        CREATE TRIGGER IF NOT EXISTS messages_insert AFTER INSERT ON messages BEGIN INSERT INTO mail_fts(rowid,subject,sender,recipients,body) VALUES(new.id,new.subject,new.sender,new.recipients,new.body); END;
        CREATE TRIGGER IF NOT EXISTS messages_delete AFTER DELETE ON messages BEGIN INSERT INTO mail_fts(mail_fts,rowid,subject,sender,recipients,body) VALUES('delete',old.id,old.subject,old.sender,old.recipients,old.body); END;
        """;
        cmd.ExecuteNonQuery();
        cmd.CommandText="PRAGMA table_info(folders)";bool hasDisplay=false;using(var reader=cmd.ExecuteReader()){while(reader.Read())if(reader.GetString(1)=="display_name")hasDisplay=true;}
        if(!hasDisplay){cmd.CommandText="ALTER TABLE folders ADD COLUMN display_name TEXT NOT NULL DEFAULT ''";cmd.ExecuteNonQuery();}
        foreach(var column in new[]{"is_local","hidden"}){cmd.CommandText="PRAGMA table_info(folders)";bool found=false;using(var r=cmd.ExecuteReader()){while(r.Read())if(r.GetString(1)==column)found=true;}if(!found){cmd.CommandText=$"ALTER TABLE folders ADD COLUMN {column} INTEGER NOT NULL DEFAULT 0";cmd.ExecuteNonQuery();}}
        if(!hasDisplay)foreach(var folder in Folders())FolderId(folder.AccountId,folder.Path,folder.Separator);
        cmd.CommandText="""
        CREATE TRIGGER IF NOT EXISTS revision_folder_insert AFTER INSERT ON folders BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_folder_update AFTER UPDATE ON folders BEGIN INSERT INTO account_revisions VALUES(new.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_folder_delete AFTER DELETE ON folders BEGIN INSERT INTO account_revisions VALUES(old.account_id,1) ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        """;cmd.ExecuteNonQuery();
        cmd.CommandText="PRAGMA user_version=4";cmd.ExecuteNonQuery();
        InitializeClient();
        MigratePortablePasswords();
    }
    public SqliteConnection Open()
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = true, DefaultTimeout = 30 }.ToString());
        db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "PRAGMA foreign_keys=ON; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=30000;"; cmd.ExecuteNonQuery(); return db;
    }
    public List<Account> Accounts()
    {
        using var db = Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT id,name,protocol,host,port,security,login,secret FROM accounts ORDER BY name";
        using var r = cmd.ExecuteReader(); var list = new List<Account>();
        while (r.Read()) list.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetString(5),r.GetString(6),r.GetString(7))); return list;
    }
    public long SaveAccount(Account a)
    {
        if(WindowsPasswordProtection&&a.Secret.Length>0&&!a.Secret.StartsWith("dpapi:v1:",StringComparison.Ordinal))a=a with{Secret=Account.ProtectWindows(a.Password)};
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = a.Id == 0 ? "INSERT INTO accounts(name,protocol,host,port,security,login,secret) VALUES($name,$protocol,$host,$port,$security,$login,$secret) RETURNING id" : "UPDATE accounts SET name=$name,protocol=$protocol,host=$host,port=$port,security=$security,login=$login,secret=$secret WHERE id=$id RETURNING id";
        cmd.Parameters.AddWithValue("$id",a.Id); cmd.Parameters.AddWithValue("$name",a.Name); cmd.Parameters.AddWithValue("$protocol",a.Protocol); cmd.Parameters.AddWithValue("$host",a.Host); cmd.Parameters.AddWithValue("$port",a.Port); cmd.Parameters.AddWithValue("$security",a.Security); cmd.Parameters.AddWithValue("$login",a.Login); cmd.Parameters.AddWithValue("$secret",a.Secret);
        return (long)cmd.ExecuteScalar()!;
    }
    public int MigratePortablePasswords()
    {
        var updates=new List<(long Id,string Secret)>();
        foreach(var account in Accounts().Where(a=>a.Secret.Length>0&&!a.Secret.StartsWith(Account.PortablePrefix,StringComparison.Ordinal)&&!a.Secret.StartsWith("dpapi:v1:",StringComparison.Ordinal)))
        {
            try{updates.Add((account.Id,ProtectCredential(account.Password)));}
            catch(InvalidOperationException){/* Archive stays readable if moved before legacy conversion. */}
        }
        if(updates.Count==0)return 0;
        using var db=Open();using var tx=db.BeginTransaction();
        foreach(var update in updates){using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="UPDATE accounts SET secret=$s WHERE id=$id";cmd.Parameters.AddWithValue("$s",update.Secret);cmd.Parameters.AddWithValue("$id",update.Id);cmd.ExecuteNonQuery();}
        tx.Commit();return updates.Count;
    }
    public long FolderId(long accountId, string path, string separator = "/")
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        if(!string.IsNullOrEmpty(separator)&&separator!="\0")
        {
            var position=path.IndexOf(separator,StringComparison.Ordinal);
            while(position>0){using var parent=db.CreateCommand();parent.CommandText="INSERT OR IGNORE INTO folders(account_id,path,separator) VALUES($a,$p,$s)";parent.Parameters.AddWithValue("$a",accountId);parent.Parameters.AddWithValue("$p",path[..position]);parent.Parameters.AddWithValue("$s",separator);parent.ExecuteNonQuery();position=path.IndexOf(separator,position+separator.Length,StringComparison.Ordinal);}
        }
        cmd.CommandText = "INSERT INTO folders(account_id,path,separator) VALUES($a,$p,$s) ON CONFLICT(account_id,path) DO UPDATE SET separator=excluded.separator,hidden=0 RETURNING id";
        cmd.Parameters.AddWithValue("$a",accountId); cmd.Parameters.AddWithValue("$p",path); cmd.Parameters.AddWithValue("$s",separator); return (long)cmd.ExecuteScalar()!;
    }
    public List<Folder> Folders(bool includeHidden=false)
    {
        using var db = Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "SELECT f.id,f.account_id,f.path,f.separator,COALESCE(c.n,0),f.display_name,f.is_local,COALESCE(c.unread,0) FROM folders f LEFT JOIN (SELECT COALESCE(l.folder_id,m.folder_id) AS fid,COUNT(*) AS n,SUM(CASE WHEN COALESCE(s.is_read,0)=0 THEN 1 ELSE 0 END) AS unread FROM messages m LEFT JOIN message_locations l ON l.message_id=m.id LEFT JOIN message_states s ON s.message_id=m.id GROUP BY fid) c ON c.fid=f.id"+(includeHidden?"":" WHERE f.hidden=0")+" ORDER BY f.path COLLATE NOCASE";
        using var r = cmd.ExecuteReader(); var list = new List<Folder>(); while(r.Read()) list.Add(new(r.GetInt64(0),r.GetInt64(1),r.GetString(2),r.GetString(3),r.GetInt64(4),r.GetString(5),r.GetBoolean(6),r.GetInt64(7))); return list;
    }
    public void RenameFolder(long id,string name)
    {
        if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(['\r','\n','\0','/','\\'])>=0)throw new ArgumentException("Укажите название папки без слешей и переводов строк.");
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="UPDATE folders SET display_name=$n WHERE id=$id";cmd.Parameters.AddWithValue("$n",name.Trim());cmd.Parameters.AddWithValue("$id",id);if(cmd.ExecuteNonQuery()!=1)throw new InvalidOperationException("Папка не найдена.");
    }
    public List<Folder> Subtree(Folder folder)=>Folders().Where(f=>f.AccountId==folder.AccountId&&(f.Id==folder.Id||(!string.IsNullOrEmpty(folder.Separator)&&folder.Separator!="\0"&&f.Path.StartsWith(folder.Path+folder.Separator,StringComparison.Ordinal)))).ToList();
    public long DeleteLocal(long? accountId,Folder? folder)=>DeleteLocalCore(accountId,folder);
    public HashSet<string> SourceKeys(long folder)
    {
        using var db = Open(); using var cmd = db.CreateCommand(); cmd.CommandText="SELECT source_key FROM messages WHERE folder_id=$f"; cmd.Parameters.AddWithValue("$f",folder);
        using var r=cmd.ExecuteReader(); var set=new HashSet<string>(StringComparer.Ordinal); while(r.Read()) set.Add(r.GetString(0)); return set;
    }
    Dictionary<long,string> DisplayFolderPaths()
    {
        using var db=Open();using var command=db.CreateCommand();command.CommandText="SELECT id,account_id,path,separator,display_name FROM folders";var rows=new List<(long Id,long Account,string Path,string Separator,string Name)>();using(var reader=command.ExecuteReader()){while(reader.Read())rows.Add((reader.GetInt64(0),reader.GetInt64(1),reader.GetString(2),reader.GetString(3),reader.GetString(4)));}
        var names=rows.ToDictionary(f=>(f.Account,f.Path),f=>f.Name);var result=new Dictionary<long,string>();
        foreach(var row in rows){if(string.IsNullOrEmpty(row.Separator)||row.Separator=="\0"){result[row.Id]=string.IsNullOrEmpty(row.Name)?row.Path:row.Name;continue;}var parts=row.Path.Split(row.Separator,StringSplitOptions.None);var prefix="";var display=new List<string>();foreach(var part in parts){prefix=prefix.Length==0?part:prefix+row.Separator+part;display.Add(names.TryGetValue((row.Account,prefix),out var name)&&!string.IsNullOrEmpty(name)?name:part);}result[row.Id]=string.Join(row.Separator,display);}
        return result;
    }
    public async Task<bool> AddStream(long account, long folder, string? sourceKey, Stream stream, CancellationToken ct)
    {
        var temp=Path.Combine(Root,"staging",Guid.NewGuid()+".eml");
        try
        {
            await using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)) await stream.CopyToAsync(output,ct);
            return AddFile(account,folder,sourceKey,temp,ct);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }
    public bool AddMessage(long account,long folder,string? key,MimeMessage message,CancellationToken ct)
    {
        var temp=Path.Combine(Root,"staging",Guid.NewGuid()+".eml");
        try { message.WriteTo(temp,ct); return AddFile(account,folder,key,temp,ct); } finally { if(File.Exists(temp)) File.Delete(temp); }
    }
    public bool AddFile(long account,long folder,string? key,string filename,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        string hash; using(var file=File.OpenRead(filename)) hash=Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
        key ??= "file:"+hash;
        using var message=MimeMessage.Load(filename,ct);
        var body=message.TextBody;
        if(string.IsNullOrWhiteSpace(body) && !string.IsNullOrEmpty(message.HtmlBody)) body=HtmlText(message.HtmlBody);
        var attachments=message.Attachments.Select((p,i)=>new AttachmentInfo(i,AttachmentName(p,i),0)).ToList();
        var relative=Path.Combine("objects",hash[..2],hash+".eml"); var destination=Path.Combine(Root,relative);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if(!File.Exists(destination)) { var pending=destination+"."+Guid.NewGuid()+".tmp"; try { File.Copy(filename,pending); File.Move(pending,destination,false); } finally { if(File.Exists(pending)) File.Delete(pending); } }
        using var db=Open(); using var cmd=db.CreateCommand();
        cmd.CommandText="INSERT OR IGNORE INTO messages(account_id,folder_id,source_key,sender,recipients,subject,date,body,raw_path,attachments,has_attachments) VALUES($a,$f,$k,$from,$to,$s,$d,$b,$r,$at,$ha)";
        cmd.Parameters.AddWithValue("$a",account); cmd.Parameters.AddWithValue("$f",folder); cmd.Parameters.AddWithValue("$k",key);
        cmd.Parameters.AddWithValue("$from",message.From.ToString()); cmd.Parameters.AddWithValue("$to",message.To+" "+message.Cc);
        cmd.Parameters.AddWithValue("$s",string.IsNullOrWhiteSpace(message.Subject)?"(без темы)":message.Subject);
        cmd.Parameters.AddWithValue("$d",message.Date==DateTimeOffset.MinValue?0:message.Date.ToUnixTimeSeconds()); cmd.Parameters.AddWithValue("$b",body??"");
        cmd.Parameters.AddWithValue("$r",relative); cmd.Parameters.AddWithValue("$at",JsonSerializer.Serialize(attachments)); cmd.Parameters.AddWithValue("$ha",attachments.Count>0?1:0);
        var added=cmd.ExecuteNonQuery()>0;if(added){cmd.CommandText="SELECT last_insert_rowid()";cmd.Parameters.Clear();ApplyNewRules(account,(long)cmd.ExecuteScalar()!);}return added;
    }
    public static string AttachmentName(MimeEntity entity,int i) => entity.ContentDisposition?.FileName ?? entity.ContentType.Name ?? (entity is MessagePart ? $"письмо-{i+1}.eml" : $"вложение-{i+1}");
    public void SaveOriginalMsg(long folder,string key,string filename)
    {
        string hash;using(var input=File.OpenRead(filename))hash=Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
        var relative=Path.Combine("objects",hash[..2],hash+".msg");var destination=Path.Combine(Root,relative);Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if(!File.Exists(destination)) {var pending=destination+"."+Guid.NewGuid()+".tmp";try{File.Copy(filename,pending);File.Move(pending,destination,false);}finally{if(File.Exists(pending))File.Delete(pending);}}
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT OR IGNORE INTO source_files(folder_id,source_key,raw_path) VALUES($f,$k,$r)";cmd.Parameters.AddWithValue("$f",folder);cmd.Parameters.AddWithValue("$k",key);cmd.Parameters.AddWithValue("$r",relative);cmd.ExecuteNonQuery();
    }
    public string? OriginalMsg(long messageId)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT s.raw_path FROM source_files s JOIN messages m ON m.folder_id=s.folder_id AND m.source_key=s.source_key WHERE m.id=$id";cmd.Parameters.AddWithValue("$id",messageId);return cmd.ExecuteScalar() is string path?OriginalPath(path):null;
    }
    static string HtmlText(string html)
    {
        var document=new HtmlAgilityPack.HtmlDocument{OptionMaxNestedChildNodes=256};try{document.LoadHtml(html);}catch{return "HTML имеет слишком сложную структуру. Оригинал письма сохранён.";}var output=new System.Text.StringBuilder();
        void Walk(HtmlAgilityPack.HtmlNode node,int depth=0)
        {
            if(depth>100||node.Name is "script" or "style" or "head" or "iframe" or "object" or "svg" or "form")return;
            if(node is HtmlAgilityPack.HtmlTextNode text) output.Append(HtmlAgilityPack.HtmlEntity.DeEntitize(text.Text));
            else { foreach(var child in node.ChildNodes)Walk(child,depth+1); if(node.Name is "br" or "p" or "div" or "tr" or "li" or "h1" or "h2" or "h3")output.AppendLine();else if(node.Name is "td" or "th")output.Append('\t'); }
        }
        Walk(document.DocumentNode);return output.ToString();
    }
    internal static bool IsInboxFolder(string path,string separator)
    {
        var name=string.IsNullOrEmpty(separator)||separator=="\0"?path:path.Split(separator,StringSplitOptions.None).Last();
        return name.Equals("INBOX",StringComparison.OrdinalIgnoreCase)||name.Equals("Входящие",StringComparison.OrdinalIgnoreCase);
    }
    public SearchResult Search(SearchFilter f,int page,int pageSize=150)
    {
        using var db=MailboxFiles.TryOpenForSearch(this,f.AccountId)??Open(); using var cmd=db.CreateCommand(); var where=new List<string>();
        void Add(string sql,string name,object value) { where.Add(sql); cmd.Parameters.AddWithValue(name,value); }
        if(f.AccountId.HasValue) Add("m.account_id=$a","$a",f.AccountId.Value);
        if(f.FolderId.HasValue) Add("((m.folder_id=$f AND NOT EXISTS(SELECT 1 FROM message_locations l WHERE l.message_id=m.id)) OR m.id IN(SELECT message_id FROM message_locations WHERE folder_id=$f))","$f",f.FolderId.Value);
        else where.Add("NOT EXISTS(SELECT 1 FROM message_locations l JOIN folders t ON t.id=l.folder_id WHERE l.message_id=m.id AND t.is_local=1 AND t.path='@local/trash')");
        if(f.InboxOnly)
        {
            db.CreateFunction<string,string,bool>("is_inbox",IsInboxFolder,isDeterministic:true);
            where.Add("EXISTS(SELECT 1 FROM folders inbox WHERE inbox.id=COALESCE((SELECT folder_id FROM message_locations WHERE message_id=m.id),m.folder_id) AND inbox.hidden=0 AND is_inbox(inbox.path,inbox.separator)=1)");
        }
        var tokens=Regex.Matches(f.Query,@"[\p{L}\p{N}_]+").Select(m=>"\""+m.Value+"\"*").ToArray();
        if(tokens.Length>0) Add("m.id IN (SELECT rowid FROM mail_fts WHERE mail_fts MATCH $q)","$q",string.Join(" AND ",tokens));
        // .NET case folding gives consistent Russian substring matching, including Ё.
        db.CreateFunction<string,string>("fold",s=>(s??"").ToUpperInvariant(),isDeterministic:true);
        db.CreateFunction<string,string,bool>("has_address",(addresses,address)=>InternetAddressList.TryParse(addresses,out var parsed)&&parsed.Mailboxes.Any(m=>m.Address.Equals(address,StringComparison.OrdinalIgnoreCase)),isDeterministic:true);
        if(!string.IsNullOrWhiteSpace(f.Sender)) Add(f.ExactSender?"has_address(m.sender,$sender)=1":"instr(fold(m.sender),$sender)>0","$sender",f.Sender!.ToUpperInvariant());
        if(!string.IsNullOrWhiteSpace(f.Subject)) Add("instr(fold(m.subject),$subject)>0","$subject",f.Subject!.ToUpperInvariant());
        if(f.Attachments) where.Add("m.has_attachments=1");
        db.CreateFunction<string,string,bool>("has_tag",(tags,tag)=>(tags??"").Split(',').Any(t=>t.Trim().Equals(tag,StringComparison.OrdinalIgnoreCase)),isDeterministic:true);
        if(f.FavoritesOnly)where.Add("EXISTS(SELECT 1 FROM message_marks k WHERE k.message_id=m.id AND k.favorite=1)");
        if(!string.IsNullOrWhiteSpace(f.Tag))Add("EXISTS(SELECT 1 FROM message_marks k WHERE k.message_id=m.id AND has_tag(k.tags,$tag)=1)","$tag",f.Tag.ToUpperInvariant());
        if(!string.IsNullOrWhiteSpace(f.Color))Add("EXISTS(SELECT 1 FROM message_marks k WHERE k.message_id=m.id AND k.color=$color)","$color",f.Color);
        if(f.From.HasValue) Add("m.date >= $from","$from",new DateTimeOffset(f.From.Value.Date).ToUnixTimeSeconds());
        if(f.To.HasValue) Add("m.date < $to","$to",new DateTimeOffset(f.To.Value.Date.AddDays(1)).ToUnixTimeSeconds());
        var clause=where.Count>0?" WHERE "+string.Join(" AND ",where):"";
        cmd.CommandText="SELECT COUNT(*) FROM messages m"+clause; var count=(long)cmd.ExecuteScalar()!;
        cmd.CommandText="SELECT m.id,m.sender,m.subject,m.date,m.has_attachments,a.name,f.path,f.id,COALESCE((SELECT is_read FROM message_states WHERE message_id=m.id),0),COALESCE((SELECT favorite FROM message_marks WHERE message_id=m.id),0),COALESCE((SELECT tags FROM message_marks WHERE message_id=m.id),''),COALESCE((SELECT color FROM message_marks WHERE message_id=m.id),'') FROM messages m JOIN accounts a ON a.id=m.account_id JOIN folders f ON f.id=COALESCE((SELECT folder_id FROM message_locations WHERE message_id=m.id),m.folder_id)"+clause+" ORDER BY m.date DESC,m.id DESC LIMIT $limit OFFSET $offset";
        cmd.Parameters.AddWithValue("$limit",pageSize); cmd.Parameters.AddWithValue("$offset",page*pageSize);
        var display=DisplayFolderPaths();using var r=cmd.ExecuteReader(); var rows=new List<MailRow>(); while(r.Read()) rows.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetInt64(3),r.GetBoolean(4),r.GetString(5),display.GetValueOrDefault(r.GetInt64(7),r.GetString(6)),r.GetBoolean(8),r.GetBoolean(9),r.GetString(10),r.GetString(11))); return new(rows,count);
    }
    public MailDetail Detail(long id)
    {
        using var db=Open(); using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT m.id,m.sender,m.recipients,m.subject,m.date,m.body,m.raw_path,m.attachments,a.name,f.path,f.id FROM messages m JOIN accounts a ON a.id=m.account_id JOIN folders f ON f.id=COALESCE((SELECT folder_id FROM message_locations WHERE message_id=m.id),m.folder_id) WHERE m.id=$id"; cmd.Parameters.AddWithValue("$id",id);
        using var r=cmd.ExecuteReader(); if(!r.Read()) throw new InvalidOperationException("Письмо не найдено.");
        return new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt64(4),r.GetString(5),OriginalPath(r.GetString(6)),r.GetString(7),r.GetString(8),DisplayFolderPaths().GetValueOrDefault(r.GetInt64(10),r.GetString(9)));
    }
    public void SaveAttachment(MailDetail detail,int index,string filename)
    {
        using var message=MimeMessage.Load(detail.RawPath); var part=message.Attachments.ElementAt(index); using var file=File.Create(filename);
        if(part is MessagePart { Message: not null } embedded) embedded.Message.WriteTo(file); else if(part is MimePart { Content: not null } mime) mime.Content.DecodeTo(file); else throw new InvalidDataException("Вложение не содержит данных.");
    }
    public void Log(string message) { File.AppendAllText(Path.Combine(Root,"operations.log"),$"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\r\n"); }
    public void Optimize() { using var db=Open(); using var cmd=db.CreateCommand(); cmd.CommandText="PRAGMA optimize;"; cmd.ExecuteNonQuery(); }
    public void Dispose() { SqliteConnection.ClearAllPools(); }
}
