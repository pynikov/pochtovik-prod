using Microsoft.Data.Sqlite;
using System.Security.Cryptography;

namespace MailArchive;

public static class MailboxFiles
{
    static readonly SemaphoreSlim Gate=new(1,1);
    public static string FilePath(ArchiveStore store,long id)=>Path.Combine(store.Root,"Ящики",$"mailbox-{id}.sqlite");
    static SqliteConnection Open(string path)
    {
        var connection=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path,Pooling=false,DefaultTimeout=30}.ToString());connection.Open();return connection;
    }
    public static void RefreshAll(ArchiveStore store,CancellationToken ct=default,IProgress<JobProgress>? progress=null)
    {
        Gate.Wait(ct);try{RefreshAllCore(store,ct,progress);}finally{Gate.Release();}
    }
    static void RefreshAllCore(ArchiveStore store,CancellationToken ct,IProgress<JobProgress>? progress)
    {
        var accounts=store.Accounts();int done=0;foreach(var account in accounts){ct.ThrowIfCancellationRequested();RefreshCore(store,account.Id,ct);progress?.Report(new($"Файл ящика: {account.Name}",++done,accounts.Count));}
        var directory=Path.Combine(store.Root,"Ящики");if(!Directory.Exists(directory))return;var allowed=accounts.Select(a=>Path.GetFullPath(FilePath(store,a.Id))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var file in Directory.EnumerateFiles(directory,"mailbox-*.sqlite"))if(!allowed.Contains(Path.GetFullPath(file)))File.Delete(file);
    }
    public static void Refresh(ArchiveStore store,long id,CancellationToken ct=default)
    {Gate.Wait(ct);try{RefreshCore(store,id,ct);}finally{Gate.Release();}}
    static void RefreshCore(ArchiveStore store,long id,CancellationToken ct)
    {
        Directory.CreateDirectory(Path.Combine(store.Root,"Ящики"));using var target=Open(FilePath(store,id));using var cmd=target.CreateCommand();
        cmd.CommandText="""
        PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL;
        CREATE TABLE IF NOT EXISTS accounts(id INTEGER PRIMARY KEY,name TEXT,protocol TEXT,host TEXT,port INTEGER,security TEXT,login TEXT,secret TEXT);
        CREATE TABLE IF NOT EXISTS folders(id INTEGER PRIMARY KEY,account_id INTEGER,path TEXT,separator TEXT,display_name TEXT,is_local INTEGER DEFAULT 0,hidden INTEGER DEFAULT 0);
        CREATE TABLE IF NOT EXISTS messages(id INTEGER PRIMARY KEY,account_id INTEGER,folder_id INTEGER,source_key TEXT,sender TEXT,recipients TEXT,subject TEXT,date INTEGER,body TEXT,raw_path TEXT,attachments TEXT,has_attachments INTEGER);
        CREATE TABLE IF NOT EXISTS source_files(folder_id INTEGER,source_key TEXT,raw_path TEXT);
        CREATE TABLE IF NOT EXISTS message_locations(message_id INTEGER PRIMARY KEY,folder_id INTEGER,previous_folder_id INTEGER);
        CREATE TABLE IF NOT EXISTS message_marks(message_id INTEGER PRIMARY KEY,favorite INTEGER NOT NULL DEFAULT 0,tags TEXT NOT NULL DEFAULT '',color TEXT NOT NULL DEFAULT '');
        CREATE TABLE IF NOT EXISTS message_states(message_id INTEGER PRIMARY KEY,is_read INTEGER NOT NULL);
        CREATE INDEX IF NOT EXISTS ix_locations_folder ON message_locations(folder_id);
        CREATE TABLE IF NOT EXISTS originals(path TEXT PRIMARY KEY,sha256 TEXT NOT NULL,content BLOB NOT NULL);
        CREATE TABLE IF NOT EXISTS mirror_meta(key TEXT PRIMARY KEY,value TEXT);
        CREATE INDEX IF NOT EXISTS ix_date ON messages(date DESC,id DESC);
        CREATE INDEX IF NOT EXISTS ix_folder_date ON messages(folder_id,date DESC,id DESC);
        CREATE VIRTUAL TABLE IF NOT EXISTS mail_fts USING fts5(subject,sender,recipients,body,content='messages',content_rowid='id',tokenize='unicode61 remove_diacritics 2',prefix='2 3 4');
        CREATE TRIGGER IF NOT EXISTS mi AFTER INSERT ON messages BEGIN INSERT INTO mail_fts(rowid,subject,sender,recipients,body) VALUES(new.id,new.subject,new.sender,new.recipients,new.body);END;
        CREATE TRIGGER IF NOT EXISTS md AFTER DELETE ON messages BEGIN INSERT INTO mail_fts(mail_fts,rowid,subject,sender,recipients,body) VALUES('delete',old.id,old.subject,old.sender,old.recipients,old.body);END;
        """;cmd.ExecuteNonQuery();foreach(var column in new[]{"is_local","hidden"}){cmd.CommandText="PRAGMA table_info(folders)";bool found=false;using(var reader=cmd.ExecuteReader()){while(reader.Read())if(reader.GetString(1)==column)found=true;}if(!found){cmd.CommandText=$"ALTER TABLE folders ADD COLUMN {column} INTEGER DEFAULT 0";cmd.ExecuteNonQuery();}}cmd.CommandText="ATTACH DATABASE $path AS source";cmd.Parameters.AddWithValue("$path",store.DatabasePath);cmd.ExecuteNonQuery();cmd.Parameters.Clear();
        using var tx=target.BeginTransaction();cmd.Transaction=tx;cmd.Parameters.AddWithValue("$id",id);
        cmd.CommandText="""
        DELETE FROM message_marks; DELETE FROM message_states; DELETE FROM message_locations; DELETE FROM messages; DELETE FROM folders; DELETE FROM source_files; DELETE FROM accounts;
        INSERT INTO accounts SELECT id,name,protocol,host,port,security,login,'' FROM source.accounts WHERE id=$id;
        INSERT INTO folders SELECT id,account_id,path,separator,display_name,is_local,hidden FROM source.folders WHERE account_id=$id;
        INSERT INTO messages SELECT * FROM source.messages WHERE account_id=$id;
        INSERT INTO message_marks SELECT k.* FROM source.message_marks k JOIN source.messages m ON m.id=k.message_id WHERE m.account_id=$id;
        INSERT INTO message_states SELECT s.* FROM source.message_states s JOIN source.messages m ON m.id=s.message_id WHERE m.account_id=$id;
        INSERT INTO source_files SELECT s.* FROM source.source_files s JOIN source.folders f ON f.id=s.folder_id WHERE f.account_id=$id;
        INSERT INTO message_locations SELECT l.* FROM source.message_locations l JOIN source.messages m ON m.id=l.message_id WHERE m.account_id=$id;
        """;cmd.ExecuteNonQuery();
        var paths=new List<string>();cmd.CommandText="SELECT raw_path FROM messages UNION SELECT raw_path FROM source_files";using(var reader=cmd.ExecuteReader()){while(reader.Read())paths.Add(reader.GetString(0));}
        foreach(var relative in paths)
        {
            ct.ThrowIfCancellationRequested();using var exists=target.CreateCommand();exists.Transaction=tx;exists.CommandText="SELECT 1 FROM originals WHERE path=$p";exists.Parameters.AddWithValue("$p",relative);if(exists.ExecuteScalar()!=null)continue;
            var bytes=File.ReadAllBytes(store.OriginalPath(relative));var hash=Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();if(hash!=Path.GetFileNameWithoutExtension(relative))throw new InvalidDataException("Контрольная сумма оригинала не совпала.");
            exists.CommandText="INSERT INTO originals(path,sha256,content) VALUES($p,$h,$b)";exists.Parameters.AddWithValue("$h",hash);exists.Parameters.AddWithValue("$b",bytes);exists.ExecuteNonQuery();
        }
        cmd.Parameters.Clear();cmd.CommandText="""
        DELETE FROM originals WHERE path NOT IN(SELECT raw_path FROM messages UNION SELECT raw_path FROM source_files);
        INSERT OR REPLACE INTO mirror_meta(key,value) VALUES('count',(SELECT COUNT(*) FROM messages)),('max',(SELECT COALESCE(MAX(id),0) FROM messages)),('name',(SELECT name FROM accounts LIMIT 1)),('revision',(SELECT COALESCE((SELECT revision FROM source.account_revisions WHERE account_id=accounts.id),0) FROM accounts LIMIT 1)),('schema','5');
        """;cmd.ExecuteNonQuery();tx.Commit();cmd.Transaction=null;cmd.CommandText="PRAGMA wal_checkpoint(TRUNCATE)";cmd.ExecuteNonQuery();
    }
    // Copy small read-state records without rebuilding MIME originals. The revision stays
    // stale until a full refresh, so search safely falls back to the main catalogue.
    public static void RefreshReadStates(ArchiveStore store)
    {
        Gate.Wait();try
        {
            foreach(var account in store.Accounts())
            {
                var path=FilePath(store,account.Id);if(!File.Exists(path))continue;
                using var target=Open(path);using var cmd=target.CreateCommand();
                cmd.CommandText="CREATE TABLE IF NOT EXISTS message_states(message_id INTEGER PRIMARY KEY,is_read INTEGER NOT NULL);CREATE TABLE IF NOT EXISTS message_marks(message_id INTEGER PRIMARY KEY,favorite INTEGER NOT NULL DEFAULT 0,tags TEXT NOT NULL DEFAULT '',color TEXT NOT NULL DEFAULT '');ATTACH DATABASE $path AS source";cmd.Parameters.AddWithValue("$path",store.DatabasePath);cmd.ExecuteNonQuery();cmd.Parameters.Clear();
                using var tx=target.BeginTransaction();cmd.Transaction=tx;cmd.CommandText="DELETE FROM message_states;INSERT INTO message_states SELECT s.* FROM source.message_states s JOIN messages m ON m.id=s.message_id;DELETE FROM message_marks;INSERT INTO message_marks SELECT s.* FROM source.message_marks s JOIN messages m ON m.id=s.message_id";cmd.ExecuteNonQuery();tx.Commit();
            }
        }finally{Gate.Release();}
    }
    public static SqliteConnection? TryOpenForSearch(ArchiveStore store,long? id)
    {
        if(!id.HasValue||!File.Exists(FilePath(store,id.Value)))return null;SqliteConnection? shard=null;
        try
        {
            using var source=store.Open();using var cmd=source.CreateCommand();cmd.CommandText="SELECT COUNT(*),COALESCE(MAX(m.id),0),a.name,COALESCE((SELECT revision FROM account_revisions WHERE account_id=a.id),0) FROM accounts a LEFT JOIN messages m ON m.account_id=a.id WHERE a.id=$id";cmd.Parameters.AddWithValue("$id",id.Value);
            long count,max,revision;string name;using(var r=cmd.ExecuteReader()){if(!r.Read()||r.IsDBNull(2))return null;count=r.GetInt64(0);max=r.GetInt64(1);name=r.GetString(2);revision=r.GetInt64(3);}
            // COUNT(*) on a left join includes the empty account row.
            if(max==0)count=0;
            shard=Open(FilePath(store,id.Value));using var check=shard.CreateCommand();check.CommandText="SELECT key,value FROM mirror_meta";var meta=new Dictionary<string,string>();using(var r=check.ExecuteReader())while(r.Read())meta[r.GetString(0)]=r.GetString(1);
            if(meta.GetValueOrDefault("schema")!="5"){shard.Dispose();return null;}
            check.CommandText="SELECT is_read FROM message_states LIMIT 0";check.ExecuteScalar();
            check.CommandText="SELECT favorite,tags,color FROM message_marks LIMIT 0";check.ExecuteScalar();
            if(meta.GetValueOrDefault("count")==count.ToString()&&meta.GetValueOrDefault("max")==max.ToString()&&meta.GetValueOrDefault("name")==name&&meta.GetValueOrDefault("revision")==revision.ToString())return shard;
        }catch(SqliteException){}shard?.Dispose();return null;
    }
}
