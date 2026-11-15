using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using MimeKit;

namespace MailArchive;

internal static class PreviewTests
{
    public static void Start(string destination)
    {
        ApplicationConfiguration.Initialize();Directory.CreateDirectory(destination);
        using var owner=new Form{ShowInTaskbar=false,Opacity=0};
        owner.Shown+=async(_,_)=>{try{await Run(destination,owner);}catch(Exception ex){File.WriteAllText(Path.Combine(destination,"error.txt"),ex.ToString());Environment.ExitCode=1;}finally{owner.Close();}};
        Application.Run(owner);
    }
    static async Task Run(string destination,Form owner)
    {
        var report=new List<string>();
        void Check(bool value,string text){if(!value)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"preview-tests.txt"),report);}
        using(var emptyImport=new ImportDialog([],null))
        {
            var panel=emptyImport.Controls.OfType<TableLayoutPanel>().Single();
            Check(panel.Controls.OfType<RoundedButton>().Where(b=>b.Text!="Отмена").All(b=>!b.Enabled),"Empty-account import dialog opens safely and disables import");
        }
        using var store=new ArchiveStore(Path.Combine(destination,"archive"));
        var a=store.SaveAccount(new(0,"Личная почта","Локальный","",993,"SSL/TLS","",""));
        var b=store.SaveAccount(new(0,"Рабочая почта","Локальный","",993,"SSL/TLS","",""));
        var inbox=store.FolderId(a,"INBOX");var second=store.FolderId(b,"Входящие");var sent=store.FolderId(a,"Sent");var nested=store.FolderId(a,"INBOX/Покупки","/");
        foreach(var (account,folder,key) in new[]{(a,inbox,"inbox"),(b,second,"second"),(a,sent,"sent"),(a,nested,"nested")})
        {
            using var mail=new MimeMessage{Subject=key,Body=new TextPart("plain"){Text="Тестовое письмо"}};store.AddMessage(account,folder,key,mail,default);
        }
        var filter=new SearchFilter(null,null,"","","",false,null,null,InboxOnly:true);
        Check(store.Search(filter,0).Count==2,"Unified inbox excludes sent mail and inbox subfolders");
        Check(store.MatchingIds(filter).Length==2,"Bulk actions use the same inbox scope as the list");
        Check(store.Search(filter with{InboxOnly=false,AccountId=a},0).Count==3,"Mailbox root still exposes all mailbox folders");
        var id=store.Search(filter with{AccountId=a},0).Rows.Single().Id;
        Check(store.Folders().Single(f=>f.Id==inbox).Unread==1,"Folder unread count includes unread mail");
        store.SetReadState([id],true);
        Check(store.Folders().Single(f=>f.Id==inbox) is {Count:1,Unread:0},"Read action updates unread count without changing total");
        var local=store.CreateLocalFolder(a,"Отложенные");store.MoveMessages([id],local);
        Check(store.Search(filter,0).Count==1,"Mail moved out of Inbox disappears from unified inbox");
        MailboxFiles.RefreshAll(store);
        Check(store.Search(filter with{AccountId=a},0).Count==0,"Inbox filtering also works with mirrored mailbox databases");
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
        using(var main=new MainForm(store){ShowInTaskbar=false})
        {
            main.Show(owner);await Task.Delay(900);
            var tree=(TreeView)typeof(MainForm).GetField("tree",fields)!.GetValue(main)!;
            Check(tree.Nodes[0].Text.Contains("входящие"),"Sidebar names the unified inbox scope");
            var tabs=(TabControl)typeof(MainForm).GetField("contentTabs",fields)!.GetValue(main)!;
            Check(tabs.SelectedTab!.Text.StartsWith("HTML"),"Formatted HTML preview is selected by default");
            typeof(MainForm).GetField("page",fields)!.SetValue(main,1);
            await (Task)typeof(MainForm).GetMethod("Search",fields)!.Invoke(main,null)!;
            Check((int)typeof(MainForm).GetField("page",fields)!.GetValue(main)! == 0,"Empty last page returns to an existing page after mail removal");
            IEnumerable<TreeNode> Nodes(TreeNodeCollection list){foreach(TreeNode node in list){yield return node;foreach(var child in Nodes(node.Nodes))yield return child;}}
            Nodes(tree.Nodes).Single(n=>n.Tag is Folder f&&f.Id==inbox).Expand();
            var visibleId=store.Search(filter,0).Rows.Single().Id;
            await (Task)typeof(MainForm).GetMethod("MarkRead",fields)!.Invoke(main,[true,false,new long[]{visibleId},false])!;
            Check(Nodes(tree.Nodes).Single(n=>n.Tag is Folder f&&f.Id==second).Tag is Folder {Unread:0},"Read action refreshes sidebar unread counts immediately");
            Check(Nodes(tree.Nodes).Single(n=>n.Tag is Folder f&&f.Id==inbox).IsExpanded,"Refreshing unread counters preserves expanded subfolders");
            using var screenshot=new Bitmap(main.Width,main.Height);main.DrawToBitmap(screenshot,new Rectangle(Point.Empty,screenshot.Size));screenshot.Save(Path.Combine(destination,"main.png"));main.Close();
        }
        byte[] Png(Color color){using var bitmap=new Bitmap(160,70);using(var g=Graphics.FromImage(bitmap)){g.Clear(color);}using var bytes=new MemoryStream();bitmap.Save(bytes,System.Drawing.Imaging.ImageFormat.Png);return bytes.ToArray();}
        var blue=Png(Color.FromArgb(25,100,225));var green=Png(Color.FromArgb(30,190,80));
        using var mailHtml=new MimeMessage();
        var builder=new BodyBuilder{HtmlBody="<style>.card{background-color:#eef3ff;padding:20px} .title{font-size:24px;color:#194a99}</style><div class='card'><h1 class='title'>Письмо с изображениями</h1><table cellpadding='0' cellspacing='0'><tr><td><img src='cid:logo@test' width='160' height='70'></td></tr></table><p>Встроенное изображение и исходное оформление.</p></div>"};
        var image=builder.LinkedResources.Add("logo.png",blue);image.ContentId="logo@test";image.ContentLocation=new Uri("images/logo.png",UriKind.Relative);mailHtml.Body=builder.ToMessageBody();
        var html=SafeMailHtml.FromMessage(mailHtml);
        Check(html.Contains("data:image/png;base64,")&&html.Contains(".card{")&&html.Contains("class=\"card\""),"CID image, CSS classes and stylesheet survive MIME rendering");
        builder.HtmlBody="<img src='images/logo.png'>";mailHtml.Body=builder.ToMessageBody();
        Check(SafeMailHtml.FromMessage(mailHtml).Contains("data:image/png;base64,"),"Content-Location resolves embedded images without CID");
        Check(SafeMailHtml.Sanitize("<style>@import url('https://example.test/style');.card{color:blue;background-image:url('https://example.test/image')}</style>").Contains(".card{color:blue;"),"Blocked external CSS resources do not discard the rest of a stylesheet");
        var hostile=SafeMailHtml.Sanitize("<img src='file:///C:/secret'><img src='data:image/svg+xml;base64,AAAA'><script>alert(1)</script><iframe src='https://example.test'></iframe><p onclick='alert(1)'>OK</p>");
        Check(!hostile.Contains("file://")&&!hostile.Contains("svg+xml")&&!hostile.Contains("<script")&&!hostile.Contains("<iframe")&&!hostile.Contains("onclick"),"Local files, SVG and active content remain blocked");
        var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var server=Task.Run(async()=>{using var client=await listener.AcceptTcpClientAsync(timeout.Token);using var stream=client.GetStream();using var reader=new StreamReader(stream,Encoding.ASCII,false,1024,true);while(await reader.ReadLineAsync(timeout.Token) is {Length:>0}){}var header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: image/png\r\nContent-Length: "+green.Length+"\r\nConnection: close\r\n\r\n");await stream.WriteAsync(header,timeout.Token);await stream.WriteAsync(green,timeout.Token);},timeout.Token);
        using(var htmlForm=new Form{ClientSize=new(850,550),ShowInTaskbar=false})
        {
            using var view=new SafeHtmlView{Dock=DockStyle.Fill};htmlForm.Controls.Add(view);htmlForm.Show(owner);
            try
            {
                await view.ShowHtml(html+"<p>Внешнее изображение:</p><img src='http://127.0.0.1:"+port+"/image.png'>");await server.WaitAsync(TimeSpan.FromSeconds(10));
                Check(view.ScriptDisabled,"WebView JavaScript stays disabled while images load");
                await view.CapturePreview(Path.Combine(destination,"html.png"));
                using(var rendered=new Bitmap(Path.Combine(destination,"html.png")))
                {
                    int bluePixels=0,greenPixels=0;
                    for(int x=0;x<rendered.Width;x+=3)for(int y=0;y<rendered.Height;y+=3){var c=rendered.GetPixel(x,y);if(c.B>180&&c.R<60&&c.G<140)bluePixels++;if(c.G>150&&c.R<60&&c.B<120)greenPixels++;}
                    Check(bluePixels>500&&greenPixels>500,"Both inline CID and external images visibly render");
                }
                await view.ShowHtml("<h2>Большое письмо</h2><p>"+new string('A',2_200_000)+"</p>");
                Check((await view.Diagnostics()).Contains("; Error=\n"),"HTML larger than NavigateToString's 2 MB limit renders");
            }
            finally{listener.Stop();htmlForm.Close();}
        }
        report.Add("ALL PREVIEW TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"preview-tests.txt"),report);
    }
}
