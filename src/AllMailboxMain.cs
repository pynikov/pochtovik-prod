namespace MailArchive;

public sealed partial class MainForm
{
    readonly RoundedButton allCleanupButton=Button("Скачать и очистить всё");
    void InitializeAllMailboxCleanup(FlowLayoutPanel toolbar)
    {
        allCleanupButton.Width=205;
        allCleanupButton.AccessibleName="Скачать почту и удалить сохранённые письма с серверов всех ящиков";
        readTips.SetToolTip(allCleanupButton,"Все IMAP-ящики: скачать письма, проверить локальные оригиналы и удалить сохранённые письма с серверов. Письма останутся в программе.");
        toolbar.Controls.Add(allCleanupButton);toolbar.Controls.SetChildIndex(allCleanupButton,toolbar.Controls.GetChildIndex(clientButton));
        allCleanupButton.Click+=async(_,_)=>await DownloadAndCleanAll();
        var backupButton=Button("Резервная копия");
        backupButton.AutoSize=true;
        toolbar.Controls.Add(backupButton);
        readTips.SetToolTip(backupButton,"Создать полную резервную копию всех ящиков на этом компьютере.");
        backupButton.Click+=async(_,_)=>{
            string destination="";
            await RunJob((progress,ct)=>{
                destination=new ServerCleanupService().CreateBackup(store,progress,ct);
                return Task.FromResult(new JobResult(0,0,0));
            },_=>"Резервная копия сохранена: "+destination,refreshMailboxes:false);
        };
        syncButton.EnabledChanged+=(_,_)=>backupButton.Enabled=syncButton.Enabled;
        // Every operation already disables the single-account sync command.
        syncButton.EnabledChanged+=(_,_)=>allCleanupButton.Enabled=syncButton.Enabled;
    }
    async Task DownloadAndCleanAll()
    {
        if(operation!=null)return;
        var accounts=store.Accounts().ToArray();var eligible=AllMailboxCleanup.Eligible(accounts);
        if(eligible.Length==0){dialogs.Message(this,"Нет IMAP-ящиков для скачивания и очистки. Локальные ящики и POP3 не очищаются этой кнопкой.");return;}
        var excluded=accounts.Where(a=>a.Protocol!="IMAP"&&a.Protocol!="Локальный").Select(a=>a.Name).ToArray();
        if(!dialogs.ConfirmAllServerCleanup(this,eligible.Select(a=>a.Name).ToArray(),excluded))return;
        var report=new AllMailboxCleanupReport();
        await RunJob(async(p,ct)=>{await new AllMailboxCleanup(store).Run(eligible,report,p,ct);return new(report.Added,report.Skipped,report.Errors);},_=>report.Summary);
        var details=report.Details;
        if(excluded.Length>0)details+="\n\nПропущены ящики без IMAP: "+string.Join(", ",excluded);
        dialogs.Message(this,details);
    }
}
