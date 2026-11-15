using MailKit;

namespace MailArchive;

internal static class NetworkIO
{
    public static Task Run(Func<CancellationToken,ITransferProgress,Task> work,Action abort,CancellationToken user,IProgress<JobProgress> progress,string stage,int idleMilliseconds)
        =>Run(async(ct,p)=>{await work(ct,p).ConfigureAwait(false);return true;},abort,user,progress,stage,idleMilliseconds);
    public static async Task<T> Run<T>(Func<CancellationToken,ITransferProgress,Task<T>> work,Action abort,CancellationToken user,IProgress<JobProgress> progress,string stage,int idleMilliseconds)
    {
        user.ThrowIfCancellationRequested();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(user);timeout.CancelAfter(idleMilliseconds);
        using var stop=timeout.Token.Register(()=>{try{abort();}catch{}});var transfer=new Watch(timeout,progress,stage,idleMilliseconds);progress.Report(new(stage));
        try{return await work(timeout.Token,transfer).ConfigureAwait(false);}
        catch(Exception ex) when(timeout.IsCancellationRequested)
        {
            if(user.IsCancellationRequested)throw new OperationCanceledException("Операция остановлена пользователем.",ex,user);
            throw new TimeoutException($"Сервер не передавал данные {idleMilliseconds/1000.0:0.#} с: {stage}.",ex);
        }
    }
    sealed class Watch(CancellationTokenSource timeout,IProgress<JobProgress> progress,string stage,int idleMilliseconds):ITransferProgress
    {
        long last;
        public void Report(long bytes)=>Report(bytes,0);
        public void Report(long bytes,long total)
        {
            try{timeout.CancelAfter(idleMilliseconds);}catch(ObjectDisposedException){return;}
            var now=Environment.TickCount64;if(now-Interlocked.Read(ref last)<250&&bytes!=total)return;Interlocked.Exchange(ref last,now);
            var text=total>0?$"{stage} · {bytes/1048576.0:0.00} / {total/1048576.0:0.00} МБ":$"{stage} · получено {bytes/1048576.0:0.00} МБ";
            progress.Report(new(text,(int)Math.Min(int.MaxValue,bytes),(int)Math.Min(int.MaxValue,total)));
        }
    }
}
