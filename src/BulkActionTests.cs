using MimeKit;

namespace MailArchive;

internal static class BulkActionTests
{
    public static async Task Run(string destination)
    {
        Directory.CreateDirectory(destination);var report=new List<string>();void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"bulk-tests.txt"),report);}
        try
        {
            using var store=new ArchiveStore(Path.Combine(destination,"Архив"));var a=store.SaveAccount(new(0,"Первый","Локальный","",993,"SSL/TLS","",""));var b=store.SaveAccount(new(0,"Второй","Локальный","",993,"SSL/TLS","",""));var origin=store.FolderId(a,"INBOX");var otherOrigin=store.FolderId(b,"INBOX");
            using var message=new MimeMessage();message.From.Add(new MailboxAddress("Тест","sender@example.test"));message.To.Add(new MailboxAddress("Архив","me@example.test"));message.Subject="Bulk original";message.Date=DateTimeOffset.UtcNow;var builder=new BodyBuilder{TextBody="bulk-mail-marker"};builder.Attachments.Add("data.txt",System.Text.Encoding.UTF8.GetBytes("attachment bytes"));message.Body=builder.ToMessageBody();
            store.AddMessage(a,origin,"imap:42:1",message,default);store.AddMessage(a,origin,"imap:42:2",message,default);store.AddMessage(b,otherOrigin,"imap:42:1",message,default);
            var ids=store.Search(new(a,origin,"","","",false,null,null),0).Rows.Select(r=>r.Id).ToArray();var other=store.Search(new(b,otherOrigin,"","","",false,null,null),0).Rows.Single().Id;var raw=store.Detail(ids[0]).RawPath;var sourceKeys=store.SourceKeys(origin);
            var target=store.CreateLocalFolder(a,"Клиенты");Check(store.MoveMessages(ids,target)==2,"Bulk move changes both messages");Check(store.Search(new(a,origin,"","","",false,null,null),0).Count==0&&store.Search(new(a,target,"","","",false,null,null),0).Count==2,"Folder filters and counts follow local move");Check(store.SourceKeys(origin).SetEquals(sourceKeys),"IMAP identity remains in original server folder");Check(!store.AddMessage(a,origin,"imap:42:1",message,default),"Resync of moved UID does not duplicate mail");
            Check(store.Folders().Single(f=>f.Id==target).Count==2&&store.Detail(ids[0]).Folder.Contains("Клиенты"),"Tree count and viewer display destination folder");
            bool rejected=false;try{store.MoveMessages([ids[0],other],target);}catch(InvalidOperationException){rejected=true;}Check(rejected&&store.Search(new(b,otherOrigin,"","","",false,null,null),0).Count==1,"Cross-account move is rejected atomically");
            MailboxFiles.RefreshAll(store);using(var shard=MailboxFiles.TryOpenForSearch(store,a))Check(shard!=null,"Mailbox file accepts local move metadata");
            Check(store.TrashMessages([ids[0],other])==2,"Trash works across multiple accounts");Check(store.Search(new(a,null,"","","",false,null,null),0).Count==1&&store.Search(new(b,null,"","","",false,null,null),0).Count==0,"Normal mailbox searches exclude Deleted");
            var trashA=store.TrashFolder(a);var trashB=store.TrashFolder(b);Check(trashA!=trashB&&store.Search(new(a,trashA,"","","",false,null,null),0).Count==1&&store.Search(new(b,trashB,"","","",false,null,null),0).Count==1,"Each mailbox has its own Deleted folder");
            Check(store.TrashMessages([ids[0]])==0,"Repeated deletion preserves restore location");Check(store.RestoreMessages([ids[0],other])==2&&store.Search(new(a,target,"","","",false,null,null),0).Count==2&&store.Search(new(b,otherOrigin,"","","",false,null,null),0).Count==1,"Restore returns messages to their prior folders");
            rejected=false;try{store.DeleteMessagesPermanently([ids[0]]);}catch(InvalidOperationException){rejected=true;}Check(rejected&&File.Exists(raw),"Permanent deletion outside Deleted is blocked");
            store.DeleteLocal(null,store.Folders().Single(f=>f.Id==origin));Check(!store.Folders().Any(f=>f.Id==origin)&&store.SourceKeys(origin).Count==2&&store.Search(new(a,target,"","","",false,null,null),0).Count==2,"Deleting source folder preserves messages moved elsewhere");
            store.TrashMessages([ids[1]]);store.DeleteLocal(null,store.Folders().Single(f=>f.Id==target));Check(store.MessageSelection([ids[1]]).Single().InTrash,"Deleting former folder does not remove a trashed message");Check(store.RestoreMessages([ids[1]])==1&&store.Folders().Any(f=>f.Id==origin)&&store.Search(new(a,origin,"","","",false,null,null),0).Count==1,"Restore falls back to original folder when prior folder is gone");
            Check(store.Search(new(null,null,"bulk-mail-marker","","",false,null,null),0).Count==2,"Full-text search remains correct after moves and folder deletion");
            store.TrashMessages([ids[1]]);Check(store.DeleteMessagesPermanently([ids[1]])==1&&File.Exists(raw),"Permanent deletion keeps shared original used by another mailbox");
            MailboxFiles.RefreshAll(store);using(var db=store.Open()){using var command=db.CreateCommand();command.CommandText="PRAGMA integrity_check";Check((string)command.ExecuteScalar()! =="ok","SQLite integrity after bulk actions");command.CommandText="PRAGMA foreign_key_check";using(var r=command.ExecuteReader())Check(!r.Read(),"Foreign keys after restore and deletion");command.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";command.ExecuteNonQuery();Check(true,"Full-text index integrity after bulk actions");}
            Check(store.Search(new(b,null,"bulk-mail-marker","","",false,null,null),0).Count==1,"Other mailbox remains searchable");
            var bTarget=store.CreateLocalFolder(b,"Работа");var fake=new ActionDialogs{Destination=bTarget};using var ui=new MainForm(store,fake){Opacity=0,ShowInTaskbar=false};ui.Show();await Task.Delay(600);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var grid=(DataGridView)typeof(MainForm).GetField("grid",flags)!.GetValue(ui)!;
            Check(grid.Columns.Contains("Marked")&&!grid.Columns["Marked"]!.ReadOnly&&grid.Columns["Marked"]!.DisplayIndex==0,"Checkbox column is editable and displayed first");Check(grid.Columns["Subject"]!.ReadOnly&&grid.MultiSelect,"Mail contents stay read-only with multi-selection enabled");
            typeof(MainForm).GetMethod("MarkPage",flags)!.Invoke(ui,null);var marked=(HashSet<long>)typeof(MainForm).GetField("marked",flags)!.GetValue(ui)!;Check(marked.Count==grid.Rows.Count&&marked.Count>0,"Header action marks the visible page");typeof(MainForm).GetMethod("ClearMarks",flags)!.Invoke(ui,null);Check(marked.Count==0,"Clear selection removes all marks");
            await (Task)typeof(MainForm).GetMethod("MoveMarked",flags)!.Invoke(ui,null)!;Check(store.Search(new(b,bTarget,"","","",false,null,null),0).Count==1,"Move command uses folder picker and moves current selection");
            async Task Act(string action)=>await (Task)typeof(MainForm).GetMethod("MutateMail",flags)!.Invoke(ui,[action,null,null])!;
            var tree=(ArchiveTreeView)typeof(MainForm).GetField("tree",flags)!.GetValue(ui)!;IEnumerable<TreeNode> Nodes(TreeNodeCollection nodes){foreach(TreeNode node in nodes){yield return node;foreach(var child in Nodes(node.Nodes))yield return child;}}
            Check(grid.Rows.Count==0,"Moved mail leaves the unified inbox immediately");
            tree.SelectedNode=Nodes(tree.Nodes).Single(n=>n.Tag is Folder f&&f.Id==bTarget);await Task.Delay(400);await (Task)typeof(MainForm).GetMethod("Search",flags)!.Invoke(ui,null)!;
            await Act("trash");Check(store.MessageSelection([other]).Single().InTrash&&grid.Rows.Count==0,"Delete command moves mail to Deleted and removes it from normal list");
            tree.SelectedNode=Nodes(tree.Nodes).Single(n=>n.Tag is Folder f&&f.Id==trashB);await Task.Delay(400);await (Task)typeof(MainForm).GetMethod("Search",flags)!.Invoke(ui,null)!;await Act("restore");Check(store.Search(new(b,bTarget,"","","",false,null,null),0).Count==1,"Restore command returns mail from Deleted to its prior folder");
            store.TrashMessages([other]);await (Task)typeof(MainForm).GetMethod("Search",flags)!.Invoke(ui,null)!;await Act("permanent");Check(store.MessageSelection([other]).Count==1,"Cancel permanent deletion leaves mail intact");fake.Approve=true;await Act("permanent");Check(store.MessageSelection([other]).Count==0,"Confirmed permanent deletion removes only selected mail");ui.Close();
            report.Add("ALL BULK ACTION TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"bulk-tests.txt"),report);
        }
        catch(Exception ex){report.Add(ex.ToString());File.WriteAllLines(Path.Combine(destination,"bulk-tests.txt"),report);throw;}
    }
    sealed class ActionDialogs:ArchiveDialogs
    {
        public long Destination;public bool Approve;
        public override long? ChooseFolder(IWin32Window owner,ArchiveStore store,long account)=>Destination;
        public override bool ConfirmDelete(IWin32Window owner,string message)=>Approve;
        public override void Message(IWin32Window owner,string message)=>throw new Exception("Unexpected UI error: "+message);
    }
}
