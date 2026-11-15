namespace MailArchive;

internal sealed record MailboxCleanupOutcome(string Mailbox,int Added,int Skipped,int Removed,string? Error);
internal sealed class AllMailboxCleanupReport
{
    public List<MailboxCleanupOutcome> Mailboxes { get; }=[];
    public bool Cancelled { get; set; }
    public int Added=>Mailboxes.Sum(x=>x.Added);
    public int Skipped=>Mailboxes.Sum(x=>x.Skipped);
    public int Removed=>Mailboxes.Sum(x=>x.Removed);
    public int Errors=>Mailboxes.Count(x=>x.Error!=null);
    public string Summary=>$"{(Cancelled?"Остановлено":"Готово")}: ящиков обработано {Mailboxes.Count}, новых писем {Added:N0}, подтверждено удалено с серверов {Removed:N0}, ошибок {Errors}.";
    public string Details=>Summary+"\n\n"+string.Join("\n",Mailboxes.Select(x=>x.Error==null?$"{x.Mailbox}: скачано {x.Added:N0}, удалено с сервера {x.Removed:N0}":$"{x.Mailbox}: {x.Error}"))+"\n\nЛокальные письма сохранены. Уже выполненное удаление с серверов не отменяется.";
}

internal sealed class AllMailboxCleanup
{
    readonly ArchiveStore store;
    readonly Func<Account,IProgress<JobProgress>,CancellationToken,Task<JobResult>> download;
    readonly Func<Account,IProgress<JobProgress>,CancellationToken,Task<int>> cleanup;
    readonly Action<CancellationToken,IProgress<JobProgress>> refresh;
    public AllMailboxCleanup(ArchiveStore store,
        Func<Account,IProgress<JobProgress>,CancellationToken,Task<JobResult>>? download=null,
        Func<Account,IProgress<JobProgress>,CancellationToken,Task<int>>? cleanup=null,
        Action<CancellationToken,IProgress<JobProgress>>? refresh=null)
    {
        this.store=store;
        this.download=download??((a,p,ct)=>new SyncService(store).Run(a,p,ct));
        this.cleanup=cleanup??((a,p,ct)=>new ServerCleanupService().RunAsync(store,a,p,ct));
        this.refresh=refresh??((ct,p)=>MailboxFiles.RefreshAll(store,ct,p));
    }
    public static Account[] Eligible(IEnumerable<Account> accounts)=>accounts.Where(x=>x.Protocol=="IMAP").ToArray();
    public async Task Run(IReadOnlyList<Account> accounts,AllMailboxCleanupReport report,IProgress<JobProgress> progress,CancellationToken ct)
    {
        var eligible=Eligible(accounts);
        for(int i=0;i<eligible.Length;i++)
        {
            var account=eligible[i];JobResult? saved=null;bool deleting=false;
            var prefix=$"Ящик {i+1}/{eligible.Length} · {account.Name}: ";
            var scoped=new ScopedProgress(value=>progress.Report(value with{Text=prefix+value.Text}));
            try
            {
                ct.ThrowIfCancellationRequested();scoped.Report(new("Скачивание писем…"));
                saved=await download(account,scoped,ct);
                if(saved.Errors>0)throw new InvalidOperationException($"Ошибок загрузки: {saved.Errors}. Сервер не очищался.");
                ct.ThrowIfCancellationRequested();refresh(ct,scoped);ct.ThrowIfCancellationRequested();
                deleting=true;var removed=await cleanup(account,scoped,ct);
                report.Mailboxes.Add(new(account.Name,saved.Added,saved.Skipped,removed,null));
                store.Log($"Все ящики · {account.Name}: новых {saved.Added}, удалено с сервера {removed}.");
            }
            catch(OperationCanceledException) when(ct.IsCancellationRequested)
            {
                report.Cancelled=true;
                report.Mailboxes.Add(new(account.Name,saved?.Added??0,saved?.Skipped??0,0,deleting?"Остановлено во время очистки. Часть сохранённых писем могла быть удалена с сервера; подробности в журнале резервной копии.":"Остановлено до очистки. Сервер не очищался."));
                store.Log($"Все ящики · {account.Name}: {report.Mailboxes[^1].Error}");throw;
            }
            catch(Exception ex)
            {
                var error=ex.Message;
                try{if(account.Password.Length>0)error=error.Replace(account.Password,"[скрыто]",StringComparison.Ordinal);}catch{}
                error+=(deleting?" Очистка остановлена; часть писем могла быть удалена. Подробности в журнале резервной копии.":" Удаление с сервера не запускалось.");
                report.Mailboxes.Add(new(account.Name,saved?.Added??0,saved?.Skipped??0,0,error));
                store.Log($"Все ящики · {account.Name}: {error}");
            }
        }
    }
    sealed class ScopedProgress(Action<JobProgress> report):IProgress<JobProgress>{public void Report(JobProgress value)=>report(value);}
}
