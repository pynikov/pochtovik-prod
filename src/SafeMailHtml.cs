using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using MimeKit;

namespace MailArchive;

public static class SafeMailHtml
{
    static readonly HashSet<string> Allowed=new("div p span br hr b strong em i u s blockquote pre code table thead tbody tfoot tr td th ul ol li h1 h2 h3 h4 h5 h6 a center font img colgroup col section article header footer".Split(' '));
    static readonly HashSet<string> Drop=new("script title iframe frame frameset object embed form input button textarea select option link base meta svg math video audio source canvas noscript template".Split(' '));
    static readonly HashSet<string> Css=new("color background background-color font-family font-size font-weight font-style text-align text-decoration white-space line-height border border-collapse border-spacing border-radius border-color border-width border-style border-top border-bottom border-left border-right padding padding-top padding-bottom padding-left padding-right margin margin-top margin-bottom margin-left margin-right width min-width max-width height min-height max-height vertical-align display float clear table-layout word-break overflow-wrap letter-spacing list-style-type".Split(' '));
    static bool SafeCss(string value)=>value.Length<100_000&&!Regex.IsMatch(value,@"[<>\\]|url\s*\(|expression|@import|behavior|binding",RegexOptions.IgnoreCase);
    static string CleanStyles(string css)
    {
        if(css.Length>100_000)return "";
        css=Regex.Replace(css,@"/\*[\s\S]*?\*/","");
        css=Regex.Replace(css,@"@import[^;{}]*;","",RegexOptions.IgnoreCase);
        return Regex.Replace(css,"url\\s*\\(\\s*(?:'[^']*'|\"[^\"]*\"|[^)]*)\\s*\\)","none",RegexOptions.IgnoreCase);
    }
    static bool SafeImage(string value)=>Regex.IsMatch(value,@"^data:image/(png|jpeg|gif|webp|bmp);base64,[a-zA-Z0-9+/=\r\n]+$",RegexOptions.IgnoreCase)||
        (Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme is "https" or "http"&&string.IsNullOrEmpty(uri.UserInfo));
    public static string FromMessage(MimeMessage message,string fallback="")
    {
        var images=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);long total=0;
        foreach(var part in message.BodyParts.OfType<MimePart>())
        {
            var type=part.ContentType.MimeType.ToLowerInvariant();
            if(type is not ("image/png" or "image/jpeg" or "image/gif" or "image/webp" or "image/bmp")||part.Content==null)continue;
            using var bytes=new LimitedImageStream(12_000_000);
            try{part.Content.DecodeTo(bytes);}catch(InvalidDataException){continue;}
            total+=bytes.Length;if(total>20_000_000)break;
            var data="data:"+type+";base64,"+Convert.ToBase64String(bytes.ToArray());
            if(!string.IsNullOrEmpty(part.ContentId))images["cid:"+part.ContentId.Trim('<','>')]=data;
            if(part.ContentLocation!=null)images[part.ContentLocation.ToString()]=data;
        }
        return Sanitize(message.HtmlBody??"<pre>"+WebUtility.HtmlEncode(message.TextBody??fallback)+"</pre>",images);
    }
    sealed class LimitedImageStream(long limit):MemoryStream
    {
        public override void Write(byte[] buffer,int offset,int count){if(Length+count>limit)throw new InvalidDataException("Image too large");base.Write(buffer,offset,count);}
        public override void Write(ReadOnlySpan<byte> buffer){if(Length+buffer.Length>limit)throw new InvalidDataException("Image too large");base.Write(buffer);}
    }
    public static string Sanitize(string html,IReadOnlyDictionary<string,string>? images=null)
    {
        if(html.Length>30_000_000)return Document("<p>HTML слишком большой. Откройте текстовую версию письма.</p>");
        var doc=new HtmlAgilityPack.HtmlDocument{OptionMaxNestedChildNodes=256};try{doc.LoadHtml(html);}catch{return Document("<p>HTML имеет слишком сложную структуру. Используйте текстовую версию письма.</p>");}var output=new StringBuilder();
        void Walk(HtmlNode node,int depth)
        {
            if(depth>80)return;if(node.NodeType==HtmlNodeType.Comment)return;
            if(node is HtmlTextNode text){output.Append(WebUtility.HtmlEncode(HtmlEntity.DeEntitize(text.Text)));return;}
            var name=node.Name.ToLowerInvariant();if(Drop.Contains(name))return;
            if(name=="style"){var css=CleanStyles(node.InnerText);if(SafeCss(css))output.Append("<style>").Append(css).Append("</style>");return;}
            if(name=="body")name="div";
            bool emit=Allowed.Contains(name);if(emit)
            {
                output.Append('<').Append(name);
                var styles=new List<string>();foreach(var raw in node.GetAttributeValue("style","").Split(';'))
                {
                    var bits=raw.Split(':',2);if(bits.Length!=2)continue;var key=bits[0].Trim().ToLowerInvariant();var value=bits[1].Trim();if(Css.Contains(key)&&value.Length<400&&SafeCss(value))styles.Add(key+":"+value);
                }
                if(styles.Count>0)output.Append(" style=\"").Append(WebUtility.HtmlEncode(string.Join(';',styles))).Append('"');
                foreach(var attr in new[]{"colspan","rowspan","width","height","cellpadding","cellspacing","border"}){var v=node.GetAttributeValue(attr,"");if(Regex.IsMatch(v,@"^\d{1,4}%?$"))output.Append(' ').Append(attr).Append("=\"").Append(v).Append('"');}
                foreach(var attr in new[]{"class","id","align","valign","bgcolor","color","face","size","dir","lang"}){var v=node.GetAttributeValue(attr,"");if(v.Length>0&&v.Length<200&&Regex.IsMatch(v,@"^[\p{L}\p{N}_#.,%\s\-]+$"))output.Append(' ').Append(attr).Append("=\"").Append(WebUtility.HtmlEncode(v)).Append('"');}
                if(name=="img")
                {
                    var src=HtmlEntity.DeEntitize(node.GetAttributeValue("src",""));
                    if(src.StartsWith("//"))src="https:"+src;
                    var key=src.StartsWith("cid:",StringComparison.OrdinalIgnoreCase)?"cid:"+Uri.UnescapeDataString(src[4..]).Trim('<','>'):src;
                    if(images!=null&&images.TryGetValue(key,out var data))src=data;
                    if(SafeImage(src))output.Append(" src=\"").Append(WebUtility.HtmlEncode(src)).Append('"');
                    output.Append(" alt=\"").Append(WebUtility.HtmlEncode(node.GetAttributeValue("alt","Изображение недоступно"))).Append("\" referrerpolicy=\"no-referrer\"");
                }
                // Links are rendered as text; no href, handlers, forms or remote resources survive.
                output.Append('>');
            }
            foreach(var child in node.ChildNodes)Walk(child,depth+1);
            if(emit&&name is not ("br" or "hr" or "img" or "col"))output.Append("</").Append(name).Append('>');
        }
        Walk(doc.DocumentNode,0);return Document(output.ToString());
    }
    static string Document(string body)=>"<!doctype html><html><head><meta charset=\"utf-8\"><meta name=\"referrer\" content=\"no-referrer\"><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'none'; style-src 'unsafe-inline'; img-src data: https: http:; connect-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'\"><style>body{font:14px/1.55 Segoe UI,Arial,sans-serif;color:#1f293b;background:white;margin:18px;overflow-wrap:anywhere}table{max-width:100%}img{max-width:100%;object-fit:contain}td,th{vertical-align:top}pre{white-space:pre-wrap}blockquote{border-left:3px solid #dfe7f8;margin-left:0;padding-left:14px;color:#65718a}.image-blocked{display:inline-block;padding:4px 8px;background:#f1f4fa;color:#66748c;border-radius:4px}a{color:#4c65e8}</style></head><body>"+body+"</body></html>";
}

public sealed class SafeHtmlView:UserControl
{
    readonly WebView2 browser=new(){Dock=DockStyle.Fill};
    readonly Label info=new(){Dock=DockStyle.Fill,Text="Подготовка безопасного HTML…",Padding=new(16),ForeColor=Palette.Muted};
    Task? initialization;string pending="",allowedDocument="";int version;string lastError="";readonly List<string> lifecycle=new();
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ScriptDisabled=>browser.CoreWebView2 is {} core&&!core.Settings.IsScriptEnabled;
    public async Task<string> Diagnostics()=>"Pending="+pending.Length+"; Error="+lastError+"\n"+string.Join("\n",lifecycle)+"\n"+browser.CoreWebView2.Source+"\n"+await browser.CoreWebView2.CallDevToolsProtocolMethodAsync("DOM.getDocument","{\"depth\":4}");
    public async Task CapturePreview(string path){await Task.Delay(500);await using var output=File.Create(path);await browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,output);}
    public SafeHtmlView(){Controls.Add(browser);Controls.Add(info);}
    async Task Initialize()
    {
        var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MailArchive","HtmlView");
        var env=await CoreWebView2Environment.CreateAsync(null,profile);await browser.EnsureCoreWebView2Async(env);
        var core=browser.CoreWebView2;var s=core.Settings;s.IsScriptEnabled=false;s.AreHostObjectsAllowed=false;s.IsWebMessageEnabled=false;s.AreDefaultScriptDialogsEnabled=false;s.AreDevToolsEnabled=false;s.AreDefaultContextMenusEnabled=false;s.IsPasswordAutosaveEnabled=false;s.IsGeneralAutofillEnabled=false;s.IsStatusBarEnabled=false;
        core.NavigationStarting+=(_,e)=>{if(e.Uri!="about:blank"&&e.Uri!=allowedDocument)e.Cancel=true;};core.FrameNavigationStarting+=(_,e)=>e.Cancel=true;core.NewWindowRequested+=(_,e)=>e.Handled=true;core.DownloadStarting+=(_,e)=>e.Cancel=true;core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
        core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);core.WebResourceRequested+=(_,e)=>
        {
            if(e.Request.Uri==allowedDocument&&e.ResourceContext==CoreWebView2WebResourceContext.Document)
            {
                e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(pending)),200,"OK","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff");return;
            }
            if(e.ResourceContext==CoreWebView2WebResourceContext.Image&&Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out var imageUri)&&imageUri.Host!="mail-preview.invalid"&&imageUri.Scheme is "https" or "http")return;
            e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(),403,"Blocked","Content-Type: text/plain");
        };
        info.Visible=false;
    }
    public async Task ShowHtml(string html)
    {
        pending=SafeMailHtml.Sanitize(html);var current=++version;allowedDocument="http://mail-preview.invalid/message/"+current;var target=allowedDocument;
        try
        {
            initialization??=Initialize();await initialization;if(IsDisposed||current!=version)return;
            var completed=new TaskCompletionSource<bool>();ulong navigation=0;
            void Starting(object? sender,CoreWebView2NavigationStartingEventArgs e){if(e.Uri==target)navigation=e.NavigationId;}
            void Loaded(object? sender,CoreWebView2NavigationCompletedEventArgs e){if(e.NavigationId==navigation)completed.TrySetResult(e.IsSuccess);}
            var core=browser.CoreWebView2;core.NavigationStarting+=Starting;core.NavigationCompleted+=Loaded;
            try{core.Navigate(target);if(!await completed.Task.WaitAsync(TimeSpan.FromSeconds(20)))throw new InvalidOperationException("HTML navigation failed");if(current==version&&!IsDisposed){info.Visible=false;browser.BringToFront();lastError="";}}
            finally{core.NavigationStarting-=Starting;core.NavigationCompleted-=Loaded;}
        }
        catch(Exception ex){lastError=ex.GetType().Name+": "+ex.Message;if(!IsDisposed&&current==version){info.Text="HTML недоступен. Используйте вкладку «Текст». Для HTML необходим Microsoft Edge WebView2 Runtime.";info.Visible=true;info.BringToFront();}}
    }
}
