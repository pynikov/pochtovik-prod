namespace MailArchive;

internal static class AllMailboxTests
{
    public static async Task Run(string destination)
    {
        Directory.CreateDirectory(destination);var lines=new List<string>();
        void Check(bool ok,string text){if(!ok)throw new Exception(text);lines.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"all-mailbox-tests.txt"),lines);}
        using var store=new ArchiveStore(Path.Combine(destination,"archive"));
        Account A(int id,string protocol="IMAP")=>new(id,"Mailbox "+id,protocol,"localhost",993,"SSL/TLS","mail"+id,Account.Protect("fixture-secret"));
        var accounts=new[]{A(1),A(2),A(3),A(4,"POP3"),A(5,"Локальный")};var calls=new List<string>();int active=0,maxActive=0;
        var engine=new AllMailboxCleanup(store,async(a,p,ct)=>{active++;maxActive=Math.Max(maxActive,active);calls.Add("download"+a.Id);await Task.Yield();active--;return new(2,3,a.Id==2?1:0);},(a,p,ct)=>{calls.Add("cleanup"+a.Id);return Task.FromResult(2);},(ct,p)=>calls.Add("verify"));
        var report=new AllMailboxCleanupReport();await engine.Run(accounts,report,new Progress<JobProgress>(),default);
        Check(calls.SequenceEqual(new[]{"download1","verify","cleanup1","download2","download3","verify","cleanup3"}),"All IMAP mailboxes run sequentially; failed download never reaches cleanup; later mailboxes continue");
        Check(maxActive==1,"No overlapping mailbox downloads");
        Check(!calls.Any(x=>x.EndsWith('4')||x.EndsWith('5')),"POP3 and local accounts never reach download or cleanup");
        Check(report.Mailboxes.Count==3&&report.Errors==1&&report.Removed==4&&report.Added==6,"Per-mailbox results and aggregate counts are retained");
        calls.Clear();report=new();engine=new(store,(a,p,ct)=>throw new IOException("cannot connect fixture-secret"),(a,p,ct)=>{calls.Add("delete");return Task.FromResult(0);},(ct,p)=>calls.Add("verify"));await engine.Run([A(1)],report,new Progress<JobProgress>(),default);
        Check(calls.Count==0&&report.Errors==1,"Connection failure does not verify or delete server mail");
        Check(!report.Details.Contains("fixture-secret"),"Credential values are redacted from error details");
        calls.Clear();report=new();engine=new(store,(a,p,ct)=>Task.FromResult(new JobResult(1,0,0)),(a,p,ct)=>{calls.Add("delete");return Task.FromResult(0);},(ct,p)=>throw new IOException("backup check failed"));await engine.Run([A(1)],report,new Progress<JobProgress>(),default);
        Check(calls.Count==0&&report.Errors==1,"Failed archive refresh prevents server deletion");
        calls.Clear();report=new();using var stop=new CancellationTokenSource();engine=new(store,(a,p,ct)=>{calls.Add("download"+a.Id);stop.Cancel();return Task.FromResult(new JobResult(1,0,0));},(a,p,ct)=>{calls.Add("delete");return Task.FromResult(0);},(ct,p)=>calls.Add("verify"));try{await engine.Run([A(1),A(2)],report,new Progress<JobProgress>(),stop.Token);}catch(OperationCanceledException){}
        Check(report.Cancelled&&calls.SequenceEqual(new[]{"download1"}),"Cancellation after download prevents deletion and remaining mailboxes");
        calls.Clear();report=new();engine=new(store,(a,p,ct)=>Task.FromResult(new JobResult(0,0,0)),(a,p,ct)=>{calls.Add("delete"+a.Id);if(a.Id==1)throw new IOException("connection lost");return Task.FromResult(1);},(ct,p)=>{});await engine.Run([A(1),A(2)],report,new Progress<JobProgress>(),default);
        Check(report.Errors==1&&report.Removed==1&&calls.SequenceEqual(new[]{"delete1","delete2"}),"Cleanup failure is reported as possibly partial and does not block other mailboxes");
        Check(report.Details.Contains("часть писем могла быть удалена"),"Partial-deletion errors are explicit");
        lines.Add("ALL MAILBOX TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"all-mailbox-tests.txt"),lines);
    }
}
