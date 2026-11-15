using System.Reflection;

namespace MailArchive;

internal static class PolishTests
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Start(string destination)
    {
        ApplicationConfiguration.Initialize();Directory.CreateDirectory(destination);using var owner=new Form{Opacity=0,ShowInTaskbar=false};owner.Shown+=async(_,_)=>{try{await Run(destination,owner);}catch(Exception ex){File.WriteAllText(Path.Combine(destination,"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{owner.Close();}};Application.Run(owner);
    }
    static async Task Run(string destination,Form owner)
    {
        var report=new List<string>();void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"polish-tests.txt"),report);}
        using var store=new ArchiveStore(Path.Combine(destination,"archive"));var id=store.SaveAccount(new(0,"Тестовая почта","IMAP","mail.example.test",993,"SSL/TLS","user@example.test",Account.Protect("fixture")));var account=store.Accounts().Single();var folder=store.CreateLocalFolder(id,"Документы");
        var forms=new (string Name,Func<Form> Create)[]{
            ("main",()=>new MainForm(store)),("account",()=>new AccountDialog(account)),("new-account",()=>new AccountDialog()),("import",()=>new ImportDialog(store.Accounts(),id)),("folder",()=>new FolderDialog(store,id)),("name",()=>new NameDialog("Переименование папки","Документы")),("sender",()=>new SenderDialog(store,account)),("contacts",()=>new ContactsForm(store,id)),("contact-editor",()=>new ContactEditor(store,new(0,id,"","",""))),("rule-editor",()=>new RuleEditor(store,new(0,id,"contains","Счёт",folder,true))),("rules",()=>new RulesForm(store,id)),("compose",()=>new ComposeForm(store,id)),("analytics",()=>new AnalyticsForm(store,id)),("security",()=>new SecurityForm(store))
        };
        foreach(var item in forms)
        {
            using var form=item.Create();form.Opacity=0;form.ShowInTaskbar=false;form.Show(owner);await Task.Delay(180);
            Check(!string.IsNullOrWhiteSpace(form.Text)&&(form.Text==AppBrand.Name||form.Text.EndsWith(" — "+AppBrand.Name)),item.Name+": descriptive branded window title");
            Check(form.Icon!=null&&form.ShowIcon,item.Name+": application icon assigned");
            using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,item.Name+".png"));}
            form.Close();
        }
        using(var icon=Icon.ExtractAssociatedIcon(Environment.ProcessPath!))
        {
            Check(icon!=null,"Executable contains an application icon");using var bmp=icon!.ToBitmap();int red=0,blue=0;for(int x=0;x<bmp.Width;x++)for(int y=0;y<bmp.Height;y++){var c=bmp.GetPixel(x,y);if(c.A<80)continue;if(c.R>c.B*1.3&&c.R>c.G*1.3)red++;if(c.B>c.R*1.3)blue++;}Check(red>3&&blue>25,"Executable icon has the mailbox blue body and red flag");
        }
        void EmptyDialog(string caption,bool expected)
        {
            using var d=new NameDialog(caption,""){Opacity=0,ShowInTaskbar=false};d.Shown+=(_,_)=>d.BeginInvoke((Action)(()=>{d.AcceptButton!.PerformClick();Check((d.DialogResult==DialogResult.OK)==expected,caption+": empty value policy");if(d.DialogResult!=DialogResult.OK)d.DialogResult=DialogResult.Cancel;}));d.ShowDialog(owner);
        }
        EmptyDialog("Теги через запятую",true);EmptyDialog("Показать тег (пусто — все)",true);EmptyDialog("Новая папка",false);
        using(var compose=new ComposeForm(store,id))
        {
            ((TextBox)typeof(ComposeForm).GetField("editor",Private)!.GetValue(compose)!).Text="Не потерять текст";((TextBox)typeof(ComposeForm).GetField("recipients",Private)!.GetValue(compose)!).Text="invalid-address";
            await (Task)typeof(ComposeForm).GetMethod("Send",Private)!.Invoke(compose,null)!;
            Check((bool)typeof(ComposeForm).GetField("dirty",Private)!.GetValue(compose)!,"Recipient validation failure preserves unsaved editor state");
            Check(store.Drafts(id).Count==0,"Invalid recipient does not start sending or create a misleading saved draft");
            Check(compose.Text.Contains("Тестовая почта"),"Compose title identifies the sender mailbox");
        }
        report.Add("ALL POLISH TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"polish-tests.txt"),report);
    }
}
