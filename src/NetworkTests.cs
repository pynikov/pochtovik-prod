using System.Diagnostics;

namespace MailArchive;

internal static class NetworkTests
{
    sealed class InlineProgress(Action<JobProgress> report):IProgress<JobProgress>{public void Report(JobProgress value)=>report(value);}
    public static async Task Run(Action<bool,string> check)
    {
        var p=new InlineProgress(_=>{});var elapsed=Stopwatch.StartNew();bool aborted=false,timedOut=false;
        try{await NetworkIO.Run(async(ct,transfer)=>await Task.Delay(10000,ct),()=>aborted=true,default,p,"Stall",150);}
        catch(TimeoutException){timedOut=true;}
        check(timedOut&&aborted&&elapsed.ElapsedMilliseconds<2500,"Network: stalled connection is aborted within idle deadline");
        using(var cancel=new CancellationTokenSource(100))
        {
            elapsed.Restart();aborted=false;bool cancelled=false;
            try{await NetworkIO.Run(async(ct,transfer)=>await Task.Delay(10000,ct),()=>aborted=true,cancel.Token,p,"Cancel",5000);}
            catch(OperationCanceledException){cancelled=true;}
            check(cancelled&&aborted&&elapsed.ElapsedMilliseconds<2500,"Network: user cancellation interrupts a stalled connection");
        }
        var events=new List<JobProgress>();aborted=false;
        await NetworkIO.Run(async(ct,transfer)=>{for(int i=1;i<=8;i++){await Task.Delay(80,ct);transfer.Report(i*1024,8192);}},()=>aborted=true,default,new InlineProgress(events.Add),"Transfer",250);
        check(!aborted&&events.Count>1&&events.Last().Text.Contains("МБ"),"Network: active transfer extends deadline and reports bytes");
    }
}
