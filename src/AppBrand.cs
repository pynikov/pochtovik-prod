using System.Reflection;
using System.Runtime.InteropServices;

namespace MailArchive;

internal static class AppBrand
{
    public const string Name="Почтовый архив";
    static readonly Lazy<Icon> appIcon=new(()=>
    {
        using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("MailArchive.AppIcon.ico")??throw new InvalidOperationException("Не найден значок приложения.");
        using var icon=new Icon(stream,256,256);return (Icon)icon.Clone();
    });
    public static Icon Icon=>appIcon.Value;
    public static string Title(string text)
    {
        text=(text??"").ReplaceLineEndings(" ").Trim();
        if(text==Name||text.EndsWith(" — "+Name,StringComparison.Ordinal))return text;
        return (text.Length>160?text[..157]+"…":text)+" — "+Name;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int change,uint flags,string item,IntPtr other);
    public static void RefreshShellIcon(){try{if(Environment.ProcessPath is {} path)SHChangeNotify(0x2000,0x0005,path,IntPtr.Zero);}catch{}}
}

public class AppForm:Form
{
    readonly Icon windowIcon;
    bool normalizing;
    public AppForm(){windowIcon=(Icon)AppBrand.Icon.Clone();Icon=windowIcon;ShowIcon=true;}
    protected override void OnTextChanged(EventArgs e)
    {
        if(!normalizing&&!string.IsNullOrWhiteSpace(Text))
        {
            var title=AppBrand.Title(Text);if(title!=Text){normalizing=true;try{Text=title;}finally{normalizing=false;}return;}
        }
        base.OnTextChanged(e);
    }
    protected override void Dispose(bool disposing){base.Dispose(disposing);if(disposing)windowIcon.Dispose();}
}
