using Microsoft.Data.Sqlite;

namespace MailArchive;

public sealed partial class ArchiveStore
{
    const string LocalRoot="@local",TrashPath="@local/trash";
    public sealed record LocalMessage(long Id,long AccountId,long SourceFolderId,long FolderId,long? PreviousFolderId,bool InTrash);
    public List<LocalMessage> MessageSelection(IEnumerable<long> ids)
    {
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,ids);var rows=ReadSelection(db,tx);tx.Commit();return rows;
    }
    static void Choose(SqliteConnection db,SqliteTransaction tx,IEnumerable<long> ids)
    {
        using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="CREATE TEMP TABLE IF NOT EXISTS chosen_messages(id INTEGER PRIMARY KEY);DELETE FROM chosen_messages";cmd.ExecuteNonQuery();cmd.CommandText="INSERT OR IGNORE INTO chosen_messages VALUES($id)";var p=cmd.Parameters.Add("$id",SqliteType.Integer);foreach(var id in ids.Distinct()){p.Value=id;cmd.ExecuteNonQuery();}
    }
    static List<LocalMessage> ReadSelection(SqliteConnection db,SqliteTransaction tx)
    {
        using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="SELECT m.id,m.account_id,m.folder_id,COALESCE(l.folder_id,m.folder_id),l.previous_folder_id,f.is_local,f.path FROM messages m LEFT JOIN message_locations l ON l.message_id=m.id JOIN folders f ON f.id=COALESCE(l.folder_id,m.folder_id) WHERE m.id IN(SELECT id FROM chosen_messages)";
        using var r=cmd.ExecuteReader();var result=new List<LocalMessage>();while(r.Read())result.Add(new(r.GetInt64(0),r.GetInt64(1),r.GetInt64(2),r.GetInt64(3),r.IsDBNull(4)?null:r.GetInt64(4),r.GetBoolean(5)&&r.GetString(6)==TrashPath));return result;
    }
    public long CreateLocalFolder(long account,string name,long? parentId=null)
    {
        if(string.IsNullOrWhiteSpace(name)||name.IndexOfAny(['\r','\n','\0','/','\\'])>=0)throw new ArgumentException("Укажите название папки без слешей.");
        var root=FolderId(account,LocalRoot);using(var db=Open()){using var cmd=db.CreateCommand();cmd.CommandText="UPDATE folders SET is_local=1,display_name='Локальные папки' WHERE id=$id";cmd.Parameters.AddWithValue("$id",root);cmd.ExecuteNonQuery();}
        var parent=parentId.HasValue?Folders().SingleOrDefault(f=>f.Id==parentId&&f.AccountId==account&&f.IsLocal):null;var path=(parent?.Path??LocalRoot)+"/"+Guid.NewGuid().ToString("N");var id=FolderId(account,path);SetLocalFolder(id,name.Trim());return id;
    }
    void SetLocalFolder(long id,string name){using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="UPDATE folders SET is_local=1,display_name=$name WHERE id=$id";cmd.Parameters.AddWithValue("$id",id);cmd.Parameters.AddWithValue("$name",name);cmd.ExecuteNonQuery();}
    public long TrashFolder(long account)
    {
        var root=FolderId(account,LocalRoot);SetLocalFolder(root,"Локальные папки");var id=FolderId(account,TrashPath);SetLocalFolder(id,"Удалённые");return id;
    }
    public int MoveMessages(IEnumerable<long> ids,long destination)
    {
        var unique=ids.Distinct().ToArray();if(unique.Length==0)return 0;var target=Folders().SingleOrDefault(f=>f.Id==destination)??throw new InvalidOperationException("Папка назначения не найдена.");
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,unique);var rows=ReadSelection(db,tx);if(rows.Count!=unique.Length||rows.Any(m=>m.AccountId!=target.AccountId))throw new InvalidOperationException("Перемещайте письма только внутри одного ящика.");
        int changed=0;foreach(var row in rows){if(row.FolderId==destination)continue;SetLocation(db,tx,row,destination);changed++;}tx.Commit();return changed;
    }
    static void SetLocation(SqliteConnection db,SqliteTransaction tx,LocalMessage row,long destination)
    {
        using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.Parameters.AddWithValue("$id",row.Id);
        if(destination==row.SourceFolderId)cmd.CommandText="DELETE FROM message_locations WHERE message_id=$id";
        else{cmd.CommandText="INSERT INTO message_locations(message_id,folder_id,previous_folder_id) VALUES($id,$f,$old) ON CONFLICT(message_id) DO UPDATE SET folder_id=excluded.folder_id,previous_folder_id=excluded.previous_folder_id";cmd.Parameters.AddWithValue("$f",destination);cmd.Parameters.AddWithValue("$old",row.FolderId);}cmd.ExecuteNonQuery();
        cmd.CommandText="UPDATE folders SET hidden=0 WHERE id=$folder";cmd.Parameters.Clear();cmd.Parameters.AddWithValue("$folder",destination);cmd.ExecuteNonQuery();
    }
    public int TrashMessages(IEnumerable<long> ids)
    {
        var rows=MessageSelection(ids);var folders=rows.Select(m=>m.AccountId).Distinct().ToDictionary(a=>a,TrashFolder);using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,rows.Select(m=>m.Id));int changed=0;
        foreach(var row in ReadSelection(db,tx)){if(row.InTrash)continue;SetLocation(db,tx,row,folders[row.AccountId]);changed++;}tx.Commit();return changed;
    }
    public int RestoreMessages(IEnumerable<long> ids)
    {
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,ids);int changed=0;foreach(var row in ReadSelection(db,tx))
        {
            if(!row.InTrash)continue;var destination=row.PreviousFolderId??row.SourceFolderId;using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="SELECT COUNT(*) FROM folders WHERE id=$id AND account_id=$a AND hidden=0";cmd.Parameters.AddWithValue("$id",destination);cmd.Parameters.AddWithValue("$a",row.AccountId);if((long)cmd.ExecuteScalar()! ==0)destination=row.SourceFolderId;SetLocation(db,tx,row,destination);changed++;
        }
        tx.Commit();return changed;
    }
    public int DeleteMessagesPermanently(IEnumerable<long> ids)
    {
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,ids);var rows=ReadSelection(db,tx);if(rows.Any(m=>!m.InTrash))throw new InvalidOperationException("Навсегда удалять можно только из папки «Удалённые».");var paths=DeleteChosen(db,tx);tx.Commit();CleanObjects(db,paths);return rows.Count;
    }
    static HashSet<string> DeleteChosen(SqliteConnection db,SqliteTransaction tx)
    {
        using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="SELECT raw_path FROM messages WHERE id IN(SELECT id FROM chosen_messages) UNION SELECT s.raw_path FROM source_files s JOIN messages m ON m.folder_id=s.folder_id AND m.source_key=s.source_key WHERE m.id IN(SELECT id FROM chosen_messages)";var paths=new HashSet<string>();using(var r=cmd.ExecuteReader())while(r.Read())paths.Add(r.GetString(0));
        cmd.CommandText="DELETE FROM source_files WHERE EXISTS(SELECT 1 FROM messages m WHERE m.id IN(SELECT id FROM chosen_messages) AND m.folder_id=source_files.folder_id AND m.source_key=source_files.source_key);DELETE FROM messages WHERE id IN(SELECT id FROM chosen_messages)";cmd.ExecuteNonQuery();return paths;
    }
    void CleanObjects(SqliteConnection db,IEnumerable<string> paths)
    {
        foreach(var relative in paths){using var cmd=db.CreateCommand();cmd.CommandText="SELECT EXISTS(SELECT 1 FROM messages WHERE raw_path=$p UNION ALL SELECT 1 FROM source_files WHERE raw_path=$p)";cmd.Parameters.AddWithValue("$p",relative);if((long)cmd.ExecuteScalar()! !=0)continue;var path=Path.GetFullPath(Path.Combine(Root,relative));if(path.StartsWith(Path.GetFullPath(Path.Combine(Root,"objects"))+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){try{File.Delete(path);}catch(IOException ex){Log("Очистка: "+ex.Message);}catch(UnauthorizedAccessException ex){Log("Очистка: "+ex.Message);}}}
    }
    public long[] MatchingIds(SearchFilter filter){var ids=new List<long>();int page=0;while(true){var result=Search(filter,page++,1000);ids.AddRange(result.Rows.Select(r=>r.Id));if(ids.Count>=result.Count||result.Rows.Count==0)return ids.ToArray();}}
    long DeleteLocalCore(long? accountId,Folder? folder)
    {
        if(folder==null&&!accountId.HasValue)throw new ArgumentException("Выберите ящик или папку.");var scope=folder!=null?Folders(true).Where(f=>f.AccountId==folder.AccountId&&(f.Id==folder.Id||f.Path.StartsWith(folder.Path+folder.Separator,StringComparison.Ordinal))).Select(f=>f.Id).ToArray():Folders(true).Where(f=>f.AccountId==accountId).Select(f=>f.Id).ToArray();
        using var db=Open();using var tx=db.BeginTransaction();using var cmd=db.CreateCommand();cmd.Transaction=tx;cmd.CommandText="CREATE TEMP TABLE IF NOT EXISTS chosen_folders(id INTEGER PRIMARY KEY);DELETE FROM chosen_folders;CREATE TEMP TABLE IF NOT EXISTS chosen_messages(id INTEGER PRIMARY KEY);DELETE FROM chosen_messages";cmd.ExecuteNonQuery();
        foreach(var id in scope){cmd.CommandText="INSERT INTO chosen_folders VALUES($f)";cmd.Parameters.Clear();cmd.Parameters.AddWithValue("$f",id);cmd.ExecuteNonQuery();}
        cmd.Parameters.Clear();cmd.CommandText="INSERT INTO chosen_messages SELECT m.id FROM messages m LEFT JOIN message_locations l ON l.message_id=m.id WHERE COALESCE(l.folder_id,m.folder_id) IN(SELECT id FROM chosen_folders)";cmd.ExecuteNonQuery();cmd.CommandText="SELECT COUNT(*) FROM chosen_messages";var deleted=(long)cmd.ExecuteScalar()!;var paths=DeleteChosen(db,tx);
        cmd.CommandText="DELETE FROM source_files WHERE folder_id IN(SELECT id FROM chosen_folders) AND NOT EXISTS(SELECT 1 FROM messages m WHERE m.folder_id=source_files.folder_id AND m.source_key=source_files.source_key);UPDATE folders SET hidden=1 WHERE id IN(SELECT id FROM chosen_folders);DELETE FROM folders WHERE id IN(SELECT id FROM chosen_folders) AND NOT EXISTS(SELECT 1 FROM messages m WHERE m.folder_id=folders.id) AND NOT EXISTS(SELECT 1 FROM message_locations l WHERE l.folder_id=folders.id)";cmd.ExecuteNonQuery();
        if(folder==null){cmd.CommandText="DELETE FROM accounts WHERE id=$a";cmd.Parameters.AddWithValue("$a",accountId!.Value);cmd.ExecuteNonQuery();}tx.Commit();CleanObjects(db,paths);return deleted;
    }
}
