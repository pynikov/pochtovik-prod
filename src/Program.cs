using System.Text;

namespace MailArchive;

internal static class Program
{
    public static string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"Данные","Архив"));
    [STAThread]
    static void Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var previewTest=Array.IndexOf(args,"--preview-self-test");if(previewTest>=0&&previewTest+1<args.Length){PreviewTests.Start(args[previewTest+1]);return;}
        var allTest=Array.IndexOf(args,"--all-mailbox-self-test");if(allTest>=0&&allTest+1<args.Length){Directory.CreateDirectory(args[allTest+1]);try{AllMailboxTests.Run(args[allTest+1]).GetAwaiter().GetResult();}catch(Exception ex){File.WriteAllText(Path.Combine(args[allTest+1],"error.txt"),ex.ToString());Environment.ExitCode=1;}return;}
        var polish=Array.IndexOf(args,"--polish-self-test");if(polish>=0&&polish+1<args.Length){PolishTests.Start(args[polish+1]);return;}
        var passwordTestArg=Array.IndexOf(args,"--password-self-test");if(passwordTestArg>=0&&passwordTestArg+1<args.Length){try{PasswordTests.Run(args[passwordTestArg+1]);}catch(Exception ex){Directory.CreateDirectory(args[passwordTestArg+1]);File.WriteAllText(Path.Combine(args[passwordTestArg+1],"error.txt"),ex.ToString());Environment.ExitCode=1;}return;}
        var htmlTest=Array.IndexOf(args,"--html-self-test");if(htmlTest>=0&&htmlTest+1<args.Length){ClientTests.StartHtml(args[htmlTest+1]);return;}
        var protocolTest=Array.IndexOf(args,"--protocol-self-test");if(protocolTest>=0&&protocolTest+1<args.Length){var destination=args[protocolTest+1];Directory.CreateDirectory(destination);try{using var fixture=new ArchiveStore(Path.Combine(destination,"archive"));var lines=new List<string>();ProtocolTests.Run(fixture,(ok,message)=>{if(!ok)throw new Exception(message);lines.Add("PASS: "+message);File.WriteAllLines(Path.Combine(destination,"protocol-tests.txt"),lines);}).GetAwaiter().GetResult();}catch(Exception ex){File.WriteAllText(Path.Combine(destination,"error.txt"),ex.ToString());Environment.ExitCode=1;}return;}
        var clientTest=Array.IndexOf(args,"--client-self-test");if(clientTest>=0&&clientTest+1<args.Length){ClientTests.Start(args[clientTest+1]);return;}
        if (args.Contains("--self-test")) { SelfTest.Run(args); return; }
        var cleanupTestArg=Array.IndexOf(args,"--cleanup-self-test");if(cleanupTestArg>=0&&cleanupTestArg+1<args.Length){try{CleanupTests.Run(args[cleanupTestArg+1]).GetAwaiter().GetResult();}catch(Exception ex){Directory.CreateDirectory(args[cleanupTestArg+1]);File.WriteAllText(Path.Combine(args[cleanupTestArg+1],"error.txt"),ex.ToString());Environment.ExitCode=1;}return;}
        var archiveArg=Array.IndexOf(args,"--archive");
        if(archiveArg>=0 && archiveArg+1<args.Length)Root=Path.GetFullPath(args[archiveArg+1]);
        var migrateArg=Array.IndexOf(args,"--migrate-passwords");
        if(migrateArg>=0&&migrateArg+1<args.Length)
        {
            try
            {
                using var store=new ArchiveStore(Root);var accounts=store.Accounts().Where(a=>a.Secret.Length>0).ToList();
                int portable=accounts.Count(a=>a.Secret.StartsWith(Account.PortablePrefix,StringComparison.Ordinal));int readable=0;
                foreach(var account in accounts){try{if(account.Password.Length>0)readable++;}catch(InvalidOperationException){}}
                File.WriteAllText(args[migrateArg+1],System.Text.Json.JsonSerializer.Serialize(new{Status="completed",SavedPasswords=accounts.Count,PortablePasswords=portable,LegacyPasswords=accounts.Count-portable,ReadablePasswords=readable}));
            }
            catch{File.WriteAllText(args[migrateArg+1],"{\"Status\":\"failed\"}");Environment.ExitCode=1;}
            return;
        }
        var renderArg=Array.IndexOf(args,"--render-ui");
        if(renderArg>=0&&renderArg+1<args.Length){UiPreview.Run(Root,args[renderArg+1]);return;}
        var syncArg=Array.IndexOf(args,"--sync-account");
        if(syncArg>=0&&syncArg+2<args.Length){SyncCommand.Run(Root,args[syncArg+1],args[syncArg+2]);return;}
        var inventoryArg=Array.IndexOf(args,"--server-inventory");if(inventoryArg>=0&&inventoryArg+2<args.Length){SyncCommand.Inventory(args[inventoryArg+1],args[inventoryArg+2]);return;}
        var inspectArg=Array.IndexOf(args,"--inspect-archive");if(inspectArg>=0&&inspectArg+1<args.Length){SyncCommand.Inspect(Root,args[inspectArg+1]);return;}
        var boxesArg=Array.IndexOf(args,"--build-mailbox-files");if(boxesArg>=0&&boxesArg+1<args.Length){SyncCommand.BuildMailboxFiles(Root,args[boxesArg+1]);return;}
        ApplicationConfiguration.Initialize();
        AppBrand.RefreshShellIcon();
        using var mutex = new Mutex(true, "Local\\MailArchive_" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Root)))[..16], out var created);
        if (!created) { MessageBox.Show("Почтовый архив уже запущен.",AppBrand.Title("Программа уже открыта"),MessageBoxButtons.OK,MessageBoxIcon.Information); return; }
        try
        {
            Directory.CreateDirectory(Root);
            using var store = new ArchiveStore(Root);
            Application.Run(new MainForm(store));
        }
        catch (Exception ex) { MessageBox.Show("Не удалось открыть архив.\n" + ex.Message, "Почтовый архив", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
