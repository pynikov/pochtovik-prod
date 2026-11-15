using System.Reflection;
using MimeKit;

namespace MailArchive;

internal static class ReadStateTests
{
    public static async Task Run(string destination,Form owner)
    {
        Directory.CreateDirectory(destination);var report=new List<string>();
        void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"read-state-tests.txt"),report);}
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        T Field<T>(MainForm form,string name)=>(T)typeof(MainForm).GetField(name,flags)!.GetValue(form)!;
        async Task Invoke(MainForm form,string method,params object?[] args)=>await (Task)typeof(MainForm).GetMethod(method,flags)!.Invoke(form,args)!;
        var root=Path.Combine(destination,"archive");
        using var store=new ArchiveStore(root);
        var a=store.SaveAccount(new(0,"Первый ящик","Локальный","",993,"SSL/TLS","",""));
        var b=store.SaveAccount(new(0,"Второй ящик","Локальный","",993,"SSL/TLS","",""));
        var folder=store.FolderId(a,"Входящие");var other=store.FolderId(b,"Входящие");
        for(int i=0;i<162;i++)
        {
            using var msg=new MimeMessage();msg.From.Add(new MailboxAddress("Отправитель","sender@example.test"));msg.Subject=i==161?"Другое письмо":"Договор "+i;msg.Date=DateTimeOffset.UnixEpoch.AddMinutes(i);
            var body=new BodyBuilder{TextBody="Read state fixture"};if(i==0)body.Attachments.Add("file.txt",new byte[]{1,2,3});msg.Body=body.ToMessageBody();
            store.AddMessage(i==161?b:a,i==161?other:folder,"fixture:"+i,msg,default);
        }
        var filter=new SearchFilter(a,folder,"","","",false,null,null);
        var ids=store.MatchingIds(filter);Check(ids.Length==161&&store.Search(filter,0).Rows.All(m=>!m.IsRead),"Existing messages without a saved state start unread");
        MailboxFiles.RefreshAll(store);
        using(var shard=MailboxFiles.TryOpenForSearch(store,a)){Check(shard!=null,"Mailbox search uses a current mirror before flag edits");}
        Check(store.SetReadState([ids[0],ids[0],long.MaxValue],true)==1,"Selected read command deduplicates IDs and ignores missing messages");
        Check(store.SetReadState([ids[0]],true)==0,"Repeated read command is idempotent");
        Check(store.Search(filter,0).Rows.Single(m=>m.Id==ids[0]).IsRead,"Read command invalidates stale mailbox search results");
        MailboxFiles.RefreshReadStates(store);
        using(var mirror=new Microsoft.Data.Sqlite.SqliteConnection("Data Source="+MailboxFiles.FilePath(store,a)))
        {
            mirror.Open();using var cmd=mirror.CreateCommand();cmd.CommandText="SELECT is_read FROM message_states WHERE message_id="+ids[0];Check(Convert.ToInt64(cmd.ExecuteScalar())==1,"Incremental mailbox file copy preserves read state");
        }
        Check(store.SetReadState([ids[0]],false)==1&&!store.Search(filter,0).Rows.Single(m=>m.Id==ids[0]).IsRead,"Unread command reverses read state");
        using var main=new MainForm(store){Opacity=0,ShowInTaskbar=false};main.Show(owner);await Task.Delay(500);await Invoke(main,"Search");
        var grid=Field<DataGridView>(main,"grid");
        var attachmentRow=grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>r.Tag is MailRow m&&m.HasAttachments);
        // Locate attachment on the second page through the public search filter.
        Field<FieldBox>(main,"subject").Text="Договор 0";await Task.Delay(400);await Invoke(main,"Search");
        Check(grid.Rows.Count==1&&Equals(grid.Rows[0].Cells["Attach"].Value,"📎")&&Equals(grid.Rows[0].Cells["Unread"].Value,"●"),"Paperclip and unread indicator are separate columns");
        main.PreviewLayout(1400,850,true);using(var icons=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(icons,new Rectangle(Point.Empty,icons.Size));icons.Save(Path.Combine(destination,"read-state-icons.png"));}
        main.PreviewLayout(1400,850,false);
        Check(!((MailRow)grid.Rows[0].Tag!).IsRead,"Selecting a preview does not silently mark mail read");
        await Invoke(main,"LoadSelected",true);
        Check(((MailRow)grid.Rows[0].Tag!).IsRead&&Equals(grid.Rows[0].Cells["Unread"].Value,""),"Opening a message marks it read and clears the dot");
        Field<RoundedButton>(main,"unreadButton").PerformClick();await Task.Delay(100);while(Field<CancellationTokenSource?>(main,"operation")!=null)await Task.Delay(20);
        Check(!store.Search(filter,1).Rows.Single(m=>m.HasAttachments).IsRead,"Visible unread button persists state");
        // All operates on a folder and filter across every page, not just visible rows.
        Field<FieldBox>(main,"subject").Text="";
        var tree=Field<ArchiveTreeView>(main,"tree");tree.SelectedNode=tree.Nodes.Cast<TreeNode>().Single(n=>n.Tag is Account account&&account.Id==a);
        await Task.Delay(400);await Invoke(main,"Search");
        Check(Field<RoundedButton>(main,"readAllButton").Visible,"Read all button is visible without checkbox selection");
        Field<RoundedButton>(main,"readAllButton").PerformClick();await Task.Delay(100);while(Field<CancellationTokenSource?>(main,"operation")!=null)await Task.Delay(20);
        Check(store.Search(filter,0,1000).Rows.All(m=>m.IsRead)&&store.Search(new(b,other,"","","",false,null,null),0).Rows.All(m=>!m.IsRead),"Read all includes 161 messages across pages and excludes the other mailbox");
        Field<HashSet<long>>(main,"marked").UnionWith(ids.Take(2));await Invoke(main,"MarkRead",false,false,null,true);
        Check(store.Search(filter,0,1000).Rows.Count(m=>!m.IsRead)==2,"Marked rows determine bulk unread targets");
        Field<FieldBox>(main,"subject").Text="Договор 158";await Task.Delay(400);await Invoke(main,"Search");
        await Invoke(main,"MarkRead",false,true,null,true);
        Check(store.Search(filter,0,1000).Rows.Count(m=>!m.IsRead)==3,"Read all scope respects active subject filter");
        Field<FieldBox>(main,"subject").Text="";await Task.Delay(400);await Invoke(main,"Search");
        main.PreviewLayout(1400,850,true);using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,"read-state-wide.png"));}
        Field<HashSet<long>>(main,"marked").UnionWith(ids.Take(73));typeof(MainForm).GetMethod("UpdateSelectionBar",flags)!.Invoke(main,null);main.PerformLayout();
        using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,"toolbar-selected.png"));}
        typeof(MainForm).GetMethod("ClearMarks",flags)!.Invoke(main,null);
        main.PreviewLayout(660,600,false);using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,"read-state-small.png"));}
        var target=store.CreateLocalFolder(a,"Моя папка");store.MoveMessages([ids[0]],target);
        var moved=store.Search(new(a,target,"","","",false,null,null),0).Rows.Single();Check(!moved.IsRead,"Read flag survives local move");
        MailboxFiles.RefreshAll(store);using(var reopened=new ArchiveStore(root))Check(reopened.Search(new(a,target,"","","",false,null,null),0).Rows.Single().IsRead==moved.IsRead,"Read state survives reopening and full mailbox refresh");
        main.Close();report.Add("ALL READ STATE TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"read-state-tests.txt"),report);
    }
}
