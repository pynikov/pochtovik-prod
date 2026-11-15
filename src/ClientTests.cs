using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using MimeKit;

namespace MailArchive;

internal static class ClientTests
{
    public static void StartHtml(string destination)
    {
        ApplicationConfiguration.Initialize();Directory.CreateDirectory(destination);using var form=new Form{ClientSize=new(800,550),ShowInTaskbar=false};using var view=new SafeHtmlView{Dock=DockStyle.Fill};form.Controls.Add(view);form.Shown+=async(_,_)=>{try{await view.ShowHtml("<h1>Безопасный HTML</h1><p>Проверка <b>форматирования</b> и таблицы.</p><table><tr><td>Сумма</td><td>12 000 ₽</td></tr></table><script>alert(1)</script><img src='https://invalid.test/tracker'>");await view.CapturePreview(Path.Combine(destination,"preview.png"));File.WriteAllText(Path.Combine(destination,"diagnostics.txt"),await view.Diagnostics());}catch(Exception ex){File.WriteAllText(Path.Combine(destination,"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{form.Close();}};Application.Run(form);
    }
    public static void Start(string destination)
    {
        ApplicationConfiguration.Initialize();Directory.CreateDirectory(destination);using var owner=new Form{Opacity=0,ShowInTaskbar=false};owner.Shown+=async(_,_)=>{try{await Run(destination,owner);}catch(Exception ex){File.WriteAllText(Path.Combine(destination,"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{owner.Close();}};Application.Run(owner);
    }
    public static async Task Run(string destination,Form owner)
    {
        var report=new List<string>();void Check(bool ok,string name){if(!ok)throw new Exception(name);report.Add("PASS: "+name);File.WriteAllLines(Path.Combine(destination,"client-tests.txt"),report);}
        using var store=new ArchiveStore(Path.Combine(destination,"archive"));
        var a=store.SaveAccount(new(0,"Личная почта","IMAP","mail.example.test",993,"SSL/TLS","alice@example.test",Account.Protect("fixture")));
        var b=store.SaveAccount(new(0,"Рабочая почта","IMAP","mail.example.test",993,"SSL/TLS","work@example.test",Account.Protect("fixture")));
        var inbox=store.FolderId(a,"INBOX");var other=store.FolderId(b,"INBOX");
        MimeMessage Message(string subject,string sender="sender@example.test",int month=1){var m=new MimeMessage{Subject=subject,Date=new DateTimeOffset(2026,month,12,10,30,0,TimeSpan.FromHours(3))};m.From.Add(new MailboxAddress("Поставщик",sender));m.To.Add(new MailboxAddress("Я","alice@example.test"));m.Body=new BodyBuilder{TextBody="Текст письма",HtmlBody="<h2 style='color:#4c65e8'>Договор</h2><p>Письмо с <b>HTML</b>.</p>"}.ToMessageBody();return m;}
        for(int i=1;i<=6;i++){using var m=Message("Счёт "+i,month:i);store.AddMessage(a,inbox,"m:"+i,m,default);}
        using(var m=Message("Рабочая переписка"))store.AddMessage(b,other,"b:1",m,default);
        var rows=store.Search(new(a,inbox,"","","",false,null,null),0).Rows;var id=rows[0].Id;
        store.SaveSender(SenderSettings.Default(store.Accounts().Single(x=>x.Id==a)) with{DisplayName="Алиса",Signature="С уважением,\nАлиса"});store.SaveSender(SenderSettings.Default(store.Accounts().Single(x=>x.Id==b)) with{DisplayName="Работа",Signature="Рабочая подпись"});
        Check(store.Sender(a).Signature.Contains("Алиса")&&store.Sender(b).Signature=="Рабочая подпись","Independent identities and signatures");
        store.SaveContact(new(0,null,"Общий контакт","shared@example.test","Общий справочник"));store.SaveContact(new(0,a,"Личный контакт","personal@example.test",""));store.SaveContact(new(0,b,"Рабочий контакт","business@example.test",""));
        Check(store.Contacts(a).Count==2&&store.Contacts(b).Count==2&&store.Contacts(null).Count==1,"Contact books include common contacts and isolate mailbox contacts");
        try{store.SaveContact(new(0,null,"Дубликат","SHARED@example.test",""));Check(false,"Duplicate contact rejection");}catch(ArgumentException){Check(true,"Case-insensitive duplicate contact rejection");}
        MailboxFiles.RefreshAll(store);
        using(var oldCache=new Microsoft.Data.Sqlite.SqliteConnection("Data Source="+MailboxFiles.FilePath(store,a))){oldCache.Open();using var c=oldCache.CreateCommand();c.CommandText="DROP TABLE message_marks;DELETE FROM mirror_meta WHERE key='schema'";c.ExecuteNonQuery();}
        using(var old=MailboxFiles.TryOpenForSearch(store,a))Check(old==null,"Legacy mailbox cache is rejected before first search");
        Check(store.Search(new(a,inbox,"","","",false,null,null),0).Count==6,"First search with an old cache falls back to the main archive");
        MailboxFiles.RefreshAll(store);store.SetMarks([id],true,"Работа, Важное, работа","#DFF3E4");
        Check(store.Search(new(a,null,"","","",false,null,null,false,true,"Работа"),0).Rows.Single().Id==id,"Favorite and tag filters work after mirrored search invalidation");
        Check(store.Search(new(a,null,"","","",false,null,null,false,false,"Раб"),0).Count==0,"Tag filter matches whole tags");
        Check(store.Search(new(a,null,"","","",false,null,null,false,false,"","#DFF3E4"),0).Count==1,"Color filter persists");
        MailboxFiles.RefreshAll(store);Check(store.Search(new(a,null,"","","",false,null,null),0).Rows.Any(m=>m.Favorite&&m.Color=="#DFF3E4"),"Mailbox file retains marks");
        var target=store.CreateLocalFolder(a,"Счета поставщика");var foreign=store.CreateLocalFolder(b,"Чужая папка");
        var ruleId=store.SaveRule(new(0,a,"contains","Счёт",target,true));using(var m=Message("Новый счёт 77"))store.AddMessage(a,inbox,"new:rule",m,default);
        Check(store.Search(new(a,target,"","","",false,null,null),0).Count==1,"Partial-subject rule moves newly imported mail automatically");
        using(var m=Message("Счёт для другого ящика"))store.AddMessage(b,other,"new:b",m,default);
        Check(store.Search(new(b,other,"","","",false,null,null),0).Count==2,"Rules are isolated by mailbox");
        try{store.SaveRule(new(0,a,"sender","sender@example.test",foreign,true));Check(false,"Cross-account rule rejected");}catch(ArgumentException){Check(true,"Cross-account target rejected");}
        var manual=store.CreateLocalFolder(a,"Вручную");store.MoveMessages([id],manual);store.ApplyRules(a);
        Check(store.MessageSelection([id]).Single().FolderId==manual,"Applying rules preserves manually moved mail");
        store.DeleteRule(new(ruleId,a,"contains","Счёт",target,true));store.SaveRule(new(0,a,"sender","exact@example.test",target,true));using(var m=Message("Тема","notexact@example.test"))store.AddMessage(a,inbox,"not-exact",m,default);using(var m=Message("Тема","exact@example.test"))store.AddMessage(a,inbox,"exact",m,default);
        Check(store.Search(new(a,inbox,"","notexact@example.test","",false,null,null),0).Count==1&&store.Search(new(a,target,"","exact@example.test","",false,null,null),0).Rows.Any(m=>m.Sender.Contains("<exact@")),"Sender rule uses exact email instead of substring");
        var stats=store.Analytics(a,new(2026,1,1),new(2026,12,31),"Месяцы");Check(stats.Periods.Count==12&&stats.Total==9&&stats.Favorites==1,"Analytics includes empty months and accurate mailbox counts");
        Check(store.Analytics(a,new(2026,1,1),new(2026,12,31),"Кварталы").Periods.Count==4&&store.Analytics(a,new(2026,1,1),new(2026,12,31),"Годы").Periods.Count==1,"Monthly, quarterly and annual grouping");
        var injection="<script>fetch('http://127.0.0.1/steal')</script><iframe src='file:///C:/secret'></iframe><form action='https://invalid.test'><input></form><img src='https://invalid.test/tracker' onerror='alert(1)'><svg onload='alert(1)'></svg><a href='javascript:alert(1)' onclick='alert(1)'>Ссылка</a><p style='background-image:url(https://invalid.test);color:#123'>Текст</p>";
        var clean=SafeMailHtml.Sanitize(injection);var parsed=new HtmlAgilityPack.HtmlDocument();parsed.LoadHtml(clean);Check(parsed.DocumentNode.SelectNodes("//script|//iframe|//form|//input|//svg|//*[@href]|//*[@onclick]|//*[@onerror]")==null&&!clean.Contains("url("),"HTML allowlist removes active content while retaining image sources");
        Check(clean.Contains("script-src 'none'")&&clean.Contains("connect-src 'none'")&&clean.Contains("img-src data: https: http:"),"CSP blocks scripts and connections while allowing images");
        Check(SafeMailHtml.Sanitize(string.Concat(Enumerable.Repeat("<div>",5000))+"deep").Contains("слишком сложную"),"HTML nesting has a bounded parse depth");
        try{store.OriginalPath("../../outside.eml");Check(false,"Archive path traversal rejected");}catch(InvalidDataException){Check(true,"Archive path traversal rejected");}
        var attach=Path.Combine(destination,"attachment.txt");File.WriteAllText(attach,"attachment bytes");var draft=new MailDraft(0,a,"to@example.test","cc@example.test","blind@example.test","Тест отправки","Текст",[attach],"draft");
        using(var built=SendingService.Build(store.Accounts().Single(x=>x.Id==a),store.Sender(a),draft))Check(built.From.Mailboxes.Single().Address=="alice@example.test"&&(built.TextBody??"").Contains("С уважением")&&built.Bcc.Count==1&&built.Attachments.Count()==1,"Composer builds sender, signature, CC/BCC and attachment MIME");
        try{using var invalid=SendingService.Build(store.Accounts().Single(x=>x.Id==a),store.Sender(a),draft with{To="x@example.test\r\nBcc: attacker@example.test"});Check(false,"Header injection rejected");}catch(ArgumentException){Check(true,"Header injection rejected");}
        await SmtpFixture(store,a,draft,false,Check);await SmtpFixture(store,a,draft,true,Check);
        var unknown=store.Drafts(a).Single(d=>d.Status=="unknown");bool rejected=false;try{store.SaveDraft(unknown with{Status="draft"});}catch(InvalidOperationException){rejected=true;}Check(rejected,"Unknown outcome cannot be silently overwritten");
        var settings=store.Sender(a);store.SaveSender(settings with{SmtpHost="smtp.example.test",SmtpPort=587,SmtpSecurity="STARTTLS"});
        async Task Snapshot(Form form,string name){using(form){form.Show(owner);await Task.Delay(250);using var bitmap=new Bitmap(form.Width,form.Height);form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(destination,name+".png"));form.Close();}}
        await Snapshot(new ComposeForm(store,a,"to@example.test"),"compose");await Snapshot(new SenderDialog(store,store.Accounts().Single(x=>x.Id==a)),"sender");await Snapshot(new ContactsForm(store,a),"contacts");await Snapshot(new RulesForm(store,a),"rules");await Snapshot(new AnalyticsForm(store,a),"analytics");await Snapshot(new SecurityForm(store),"security");
        using(var htmlForm=new Form{ClientSize=new(800,550),ShowInTaskbar=false}){using var view=new SafeHtmlView{Dock=DockStyle.Fill};htmlForm.Controls.Add(view);htmlForm.Show(owner);await view.ShowHtml("<h1>Безопасное HTML-письмо</h1><p>Форматирование <b>сохранено</b>. Изображения поддерживаются.</p><table style='border:1px solid #ddd'><tr><th>Позиция</th><th>Сумма</th></tr><tr><td>Услуга</td><td>12 000 ₽</td></tr></table>"+injection);Check(view.ScriptDisabled,"WebView2 runtime disables JavaScript");await view.CapturePreview(Path.Combine(destination,"safe-html.png"));File.WriteAllText(Path.Combine(destination,"html-diagnostics.json"),await view.Diagnostics());using(var rendered=new Bitmap(Path.Combine(destination,"safe-html.png"))){int pixels=0;for(int x=0;x<rendered.Width;x+=4)for(int y=0;y<rendered.Height;y+=4)if(rendered.GetPixel(x,y).R<240)pixels++;Check(pixels>30,"HTML content is visibly rendered, not a blank page");}htmlForm.Close();}
        store.ProtectSavedCredentials();Check(store.WindowsPasswordProtection&&store.Accounts().Where(x=>x.Secret.Length>0).All(x=>x.Secret.StartsWith("dpapi:v1:")&&x.Password=="fixture"),"Opt-in Windows protection preserves saved passwords");Check(store.ProtectCredential("new").StartsWith("dpapi:v1:"),"New credentials follow Windows protection policy");
        using(var reopened=new ArchiveStore(store.Root))Check(reopened.WindowsPasswordProtection&&reopened.Accounts().Single(x=>x.Id==a).Password=="fixture","Restart does not downgrade Windows-protected secrets");
        report.Add("ALL CLIENT TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"client-tests.txt"),report);
    }
    static async Task SmtpFixture(ArchiveStore store,long account,MailDraft draft,bool dropReply,Action<bool,string> check)
    {
        using var rsa=RSA.Create(2048);var request=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);using var generated=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1),DateTimeOffset.UtcNow.AddDays(1));using var certificate=X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx),"",X509KeyStorageFlags.Exportable);var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(25));int connections=0,recipients=0;string received="";
        var server=Task.Run(async()=>{using var tcp=await listener.AcceptTcpClientAsync(timeout.Token);connections++;using var tls=new SslStream(tcp.GetStream());await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=certificate,EnabledSslProtocols=System.Security.Authentication.SslProtocols.Tls12},timeout.Token);using var reader=new StreamReader(tls,Encoding.UTF8,false,1024,true);using var writer=new StreamWriter(tls,new UTF8Encoding(false),1024,true){NewLine="\r\n",AutoFlush=true};await writer.WriteLineAsync("220 localhost ESMTP fixture");while(await reader.ReadLineAsync(timeout.Token) is {} line){var verb=line.Split(' ')[0].ToUpperInvariant();if(verb=="EHLO")await writer.WriteLineAsync("250-localhost\r\n250-AUTH PLAIN\r\n250 SIZE 52428800");else if(verb=="AUTH")await writer.WriteLineAsync("235 authenticated");else if(verb=="MAIL")await writer.WriteLineAsync("250 sender OK");else if(verb=="RCPT"){recipients++;await writer.WriteLineAsync("250 recipient OK");}else if(verb=="DATA"){await writer.WriteLineAsync("354 send content");var data=new StringBuilder();while(await reader.ReadLineAsync(timeout.Token) is {} text&&text!=".")data.AppendLine(text.StartsWith("..")?text[1..]:text);received=data.ToString();if(dropReply)break;await writer.WriteLineAsync("250 message accepted");}else if(verb=="QUIT"){await writer.WriteLineAsync("221 bye");break;}else await writer.WriteLineAsync("250 OK");}},timeout.Token);
        var original=store.Sender(account);store.SaveSender(original with{SmtpHost="127.0.0.1",SmtpPort=port,SmtpSecurity="SSL/TLS",SmtpLogin="fixture"});
        try{await new SendingService(store).Send(draft with{Id=0},timeout.Token,()=>new MailKit.Net.Smtp.SmtpClient{ServerCertificateValidationCallback=(_,_,_,_)=>true});check(!dropReply,"SMTP acknowledged send");}catch(InvalidOperationException) when(dropReply){check(true,"Ambiguous SMTP outcome is surfaced without retry");}
        await server;listener.Stop();check(connections==1&&recipients==3,"SMTP uses one connection and sends all envelope recipients");using var wire=MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(received)));check(wire.Bcc.Count==0&&wire.Attachments.Count()==1,"BCC is absent from wire headers and attachments survive SMTP");
        store.SaveSender(original);
    }
}
