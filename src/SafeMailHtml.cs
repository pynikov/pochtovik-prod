using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MailArchive;

public static class SafeMailHtml
{
    static readonly HashSet<string> Allowed=new("div p span br hr b strong em i u s blockquote pre code table thead tbody tfoot tr td th ul ol li h1 h2 h3 h4 h5 h6 a center font".Split(' '));
    static readonly HashSet<string> Drop=new("script style iframe frame frameset object embed form input button textarea select option link base meta svg math video audio source canvas noscript template".Split(' '));
    static readonly HashSet<string> Css=new("color background-color font-family font-size font-weight font-style text-align text-decoration white-space line-height border border-collapse border-color border-width border-style padding margin width max-width height vertical-align".Split(' '));
    public static string Sanitize(string html)
    {
        if(html.Length>2_000_000)return Document("<p>HTML слишком большой. Откройте текстовую версию письма.</p>");
        var doc=new HtmlAgilityPack.HtmlDocument{OptionMaxNestedChildNodes=256};try{doc.LoadHtml(html);}catch{return Document("<p>HTML имеет слишком сложную структуру. Используйте текстовую версию письма.</p>");}var output=new StringBuilder();
        void Walk(HtmlNode node,int depth)
        {
            if(depth>80)return;if(node.NodeType==HtmlNodeType.Comment)return;
            if(node is HtmlTextNode text){output.Append(WebUtility.HtmlEncode(HtmlEntity.DeEntitize(text.Text)));return;}
            var name=node.Name.ToLowerInvariant();if(Drop.Contains(name))return;
            if(name=="img"){output.Append("<span class=\"image-blocked\">[Изображение: ").Append(WebUtility.HtmlEncode(node.GetAttributeValue("alt","внешняя загрузка отключена"))).Append("]</span>");return;}
            bool emit=Allowed.Contains(name);if(emit)
            {
                output.Append('<').Append(name);
                var styles=new List<string>();foreach(var raw in node.GetAttributeValue("style","").Split(';'))
                {
                    var bits=raw.Split(':',2);if(bits.Length!=2)continue;var key=bits[0].Trim().ToLowerInvariant();var value=bits[1].Trim();if(Css.Contains(key)&&value.Length<180&&Regex.IsMatch(value,@"^[a-zA-Z0-9#(),.%\s\-]+$")&&!Regex.IsMatch(value,"url|expression|import|behavior|binding",RegexOptions.IgnoreCase))styles.Add(key+":"+value);
                }
                if(styles.Count>0)output.Append(" style=\"").Append(WebUtility.HtmlEncode(string.Join(';',styles))).Append('"');
                foreach(var attr in new[]{"colspan","rowspan","width","height"}){var v=node.GetAttributeValue(attr,"");if(Regex.IsMatch(v,@"^\d{1,4}%?$"))output.Append(' ').Append(attr).Append("=\"").Append(v).Append('"');}
                // Links are rendered as text; no href, handlers, forms or remote resources survive.
                output.Append('>');
            }
            foreach(var child in node.ChildNodes)Walk(child,depth+1);
            if(emit&&name is not ("br" or "hr"))output.Append("</").Append(name).Append('>');
        }
        Walk(doc.DocumentNode,0);return Document(output.ToString());
    }
    static string Document(string body)=>"<!doctype html><html><head><meta charset=\"utf-8\"><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'none'; style-src 'unsafe-inline'; img-src 'none'; connect-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'\"><style>body{font:14px/1.55 Segoe UI,Arial,sans-serif;color:#1f293b;background:white;margin:18px;overflow-wrap:anywhere}table{max-width:100%;border-collapse:collapse}td,th{padding:4px}pre{white-space:pre-wrap}blockquote{border-left:3px solid #dfe7f8;margin-left:0;padding-left:14px;color:#65718a}.image-blocked{display:inline-block;padding:4px 8px;background:#f1f4fa;color:#66748c;border-radius:4px}a{color:#4c65e8}</style></head><body>"+body+"</body></html>";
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
        core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);core.WebResourceRequested+=(_,e)=>{if(e.Request.Uri!="about:blank"&&e.Request.Uri!=allowedDocument)e.Response=core.Environment.CreateWebResourceResponse(new MemoryStream(),403,"Blocked","Content-Type: text/plain");};
        info.Visible=false;
    }
    public async Task ShowHtml(string html)
    {
        pending=SafeMailHtml.Sanitize(html);allowedDocument="data:text/html;charset=utf-8;base64,"+Convert.ToBase64String(Encoding.UTF8.GetBytes(pending));var current=++version;
        try{initialization??=Initialize();await initialization;if(IsDisposed||current!=version)return;var completed=new TaskCompletionSource<bool>();void Loaded(object? sender,CoreWebView2NavigationCompletedEventArgs e)=>completed.TrySetResult(e.IsSuccess);browser.CoreWebView2.NavigationCompleted+=Loaded;try{browser.NavigateToString(pending);if(!await completed.Task.WaitAsync(TimeSpan.FromSeconds(12)))throw new InvalidOperationException("HTML navigation failed");if(current==version&&!IsDisposed){info.Visible=false;browser.BringToFront();lastError="";}}finally{browser.CoreWebView2.NavigationCompleted-=Loaded;}}
        catch(Exception ex){lastError=ex.GetType().Name+": "+ex.Message;if(!IsDisposed&&current==version){info.Text="HTML недоступен. Используйте вкладку «Текст». Для HTML необходим Microsoft Edge WebView2 Runtime.";info.Visible=true;info.BringToFront();}}
    }
}
