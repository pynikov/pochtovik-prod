using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Search;
using MailKit.Security;

namespace MailArchive;

public sealed class SyncService(ArchiveStore store, System.Net.Security.RemoteCertificateValidationCallback? testCertificateValidator = null,int idleTimeoutMilliseconds=45000,int maxAttempts=3)
{
    // A server can return a tagged NO even when the connection is still open.
    internal static bool IsTransient(Exception ex) =>
        ex is TimeoutException or IOException or System.Net.Sockets.SocketException
            or ImapProtocolException or ServiceNotConnectedException ||
        ex is ImapCommandException && ex.Message.Contains("problems with connection", StringComparison.OrdinalIgnoreCase);

    public async Task<JobResult> Run(Account account,IProgress<JobProgress> progress,CancellationToken ct)
    {
        long Count()
        {
            using var db=store.Open(); using var cmd=db.CreateCommand();
            cmd.CommandText="SELECT COUNT(*) FROM messages WHERE account_id=$a";
            cmd.Parameters.AddWithValue("$a",account.Id);
            return (long)cmd.ExecuteScalar()!;
        }
        var before=Count();
        var checkpoint=before;
        int failures=0;
        for(int attempt=1;;attempt++)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var result=await RunOnce(account,progress,ct,failures>0);
                var added=(int)Math.Max(0,Count()-before);
                return new(added,Math.Max(0,result.Skipped-Math.Max(0,added-result.Added)),result.Errors);
            }
            catch(Exception ex) when(!ct.IsCancellationRequested && IsTransient(ex))
            {
                var current=Count();
                if(account.Protocol=="IMAP" && current>checkpoint) failures=0;
                checkpoint=current;
                failures++;
                int limit=account.Protocol=="IMAP"?100:maxAttempts;
                store.Log($"{account.Protocol}, ящик {account.Id}, попытка {attempt}: {ex.GetType().Name}, новых {current-before}, сбой {failures}/{maxAttempts}.");
                if(failures>=maxAttempts || attempt>=limit) throw;
                int delay=Math.Min(15,failures*2);
                progress.Report(new($"Соединение прервано. Сохранено новых писем: {current-before:N0}. Повтор через {delay} с…"));
                await Task.Delay(TimeSpan.FromSeconds(delay),ct);
            }
        }
    }
    async Task<JobResult> RunOnce(Account account,IProgress<JobProgress> progress,CancellationToken ct,bool singleMode)
    {
        if(account.Protocol=="Локальный") throw new InvalidOperationException("Это локальный ящик. Используйте импорт файлов.");
        var password=account.Password;
        if(string.IsNullOrEmpty(password)) throw new InvalidOperationException("Откройте настройки ящика и укажите пароль приложения.");
        var added=0; var skipped=0; var errors=0;
        var security=account.Security=="STARTTLS"?SecureSocketOptions.StartTls:SecureSocketOptions.SslOnConnect;
        progress.Report(new("Подключение к "+account.Host+"…"));
        if(account.Protocol=="POP3")
        {
            using var client=new Pop3Client { Timeout=120000,SslProtocols=System.Security.Authentication.SslProtocols.Tls12|System.Security.Authentication.SslProtocols.Tls13 };
            Task<T> Net<T>(string stage,Func<CancellationToken,Task<T>> call)=>NetworkIO.Run((token,p)=>call(token),client.Dispose,ct,progress,stage,idleTimeoutMilliseconds);
            Task NetVoid(string stage,Func<CancellationToken,Task> call)=>NetworkIO.Run((token,p)=>call(token),client.Dispose,ct,progress,stage,idleTimeoutMilliseconds);
            if(testCertificateValidator!=null) client.ServerCertificateValidationCallback=testCertificateValidator;
            await NetVoid("Подключение POP3",t=>client.ConnectAsync(account.Host,account.Port,security,t)); await NetVoid("Вход в ящик",t=>client.AuthenticateAsync(account.Login,password,t));
            if(!client.Capabilities.HasFlag(Pop3Capabilities.UIDL)) throw new InvalidOperationException("POP3-сервер не поддерживает UIDL: безопасное продолжение невозможно. Используйте IMAP.");
            var folder=store.FolderId(account.Id,"Входящие"); var known=store.SourceKeys(folder); var uids=await Net("Список писем POP3",t=>client.GetMessageUidsAsync(t));
            for(int i=0;i<uids.Count;i++)
            {
                ct.ThrowIfCancellationRequested(); var key="pop:"+uids[i];
                if(known.Contains(key)) skipped++;
                else
                {
                    try { await NetworkIO.Run(async(t,p)=>{using var stream=await client.GetStreamAsync(i,false,t,p);if(await store.AddStream(account.Id,folder,key,stream,t))added++;else skipped++;},client.Dispose,ct,progress,$"POP3: письмо {i+1}/{uids.Count}",idleTimeoutMilliseconds); }
                    catch(OperationCanceledException) { throw; }
                    catch(Exception ex) when(client.IsConnected) { errors++; store.Log($"POP3 сообщение {i+1}: {ex.Message}"); }
                }
                progress.Report(new($"POP3: {i+1:N0} / {uids.Count:N0} · сохранено {added:N0}",i+1,uids.Count));
            }
            await NetVoid("Завершение POP3",t=>client.DisconnectAsync(true,t));
        }
        else
        {
            using var client=new ImapClient { Timeout=120000,SslProtocols=System.Security.Authentication.SslProtocols.Tls12|System.Security.Authentication.SslProtocols.Tls13 };
            Task<T> Net<T>(string stage,Func<CancellationToken,Task<T>> call)=>NetworkIO.Run((token,p)=>call(token),client.Dispose,ct,progress,stage,idleTimeoutMilliseconds);
            Task NetVoid(string stage,Func<CancellationToken,Task> call)=>NetworkIO.Run((token,p)=>call(token),client.Dispose,ct,progress,stage,idleTimeoutMilliseconds);
            if(testCertificateValidator!=null) client.ServerCertificateValidationCallback=testCertificateValidator;
            await NetVoid("Подключение IMAP",t=>client.ConnectAsync(account.Host,account.Port,security,t)); await NetVoid("Вход в ящик",t=>client.AuthenticateAsync(account.Login,password,t));
            var all=new Dictionary<string,IMailFolder>(StringComparer.Ordinal);
            async Task Walk(IMailFolder folder)
            {
                ct.ThrowIfCancellationRequested(); if(!all.TryAdd(folder.FullName,folder)) return;
                store.FolderId(account.Id,folder.FullName,folder.DirectorySeparator.ToString());
                if(!folder.Attributes.HasFlag(FolderAttributes.NoInferiors)) foreach(var sub in await Net("Список подпапок",t=>folder.GetSubfoldersAsync(false,t))) await Walk(sub);
            }
            foreach(var ns in client.PersonalNamespaces)
                foreach(var folder in await Net("Список папок",t=>client.GetFoldersAsync(ns,StatusItems.None,false,t))) await Walk(folder);
            if(!all.ContainsKey(client.Inbox.FullName)) await Walk(client.Inbox);
            var number=0;
            foreach(var folder in all.Values)
            {
                ct.ThrowIfCancellationRequested(); number++;
                if(folder.Attributes.HasFlag(FolderAttributes.NoSelect)) continue;
                try
                {
                    await Net("Открытие папки "+folder.FullName,t=>folder.OpenAsync(FolderAccess.ReadOnly,t));
                    var folderId=store.FolderId(account.Id,folder.FullName,folder.DirectorySeparator.ToString());
                    var known=store.SourceKeys(folderId); var uids=await Net("Список писем: "+folder.FullName,t=>folder.SearchAsync(SearchQuery.All,t)); var prefix=$"imap:{folder.UidValidity}:";
                    var missing=uids.Where(uid=>!known.Contains(prefix+uid.Id)).ToList(); skipped+=uids.Count-missing.Count; var done=uids.Count-missing.Count;
                    progress.Report(new($"{folder.FullName}: новых для загрузки {missing.Count:N0}",done,uids.Count));
                    foreach(var chunk in missing.Chunk(missing.Count<=10?1:singleMode?10:25))
                    {
                        ct.ThrowIfCancellationRequested();
                        var received=new HashSet<uint>();
                        await NetworkIO.Run(async(t,p)=>
                        {
                            async Task Save(UniqueId uid,Stream stream,CancellationToken token){received.Add(uid.Id);try{if(await store.AddStream(account.Id,folderId,prefix+uid.Id,stream,token))added++;else skipped++;}catch(OperationCanceledException){throw;}catch(Exception ex){errors++;store.Log($"IMAP {folder.FullName}, UID {uid.Id}: {ex.Message}");}done++;progress.Report(new($"Папка {number}/{all.Count}: {folder.FullName} · {done:N0}/{uids.Count:N0} · новых {added:N0}",done,uids.Count));}
                            if(chunk.Length==1){using var stream=await folder.GetStreamAsync(chunk[0],t,p);await Save(chunk[0],stream,t);}
                            else await ((IImapFolder)folder).GetStreamsAsync(chunk,(_,index,uid,stream,token)=>Save(uid,stream,token),t,p);
                        },client.Dispose,ct,progress,$"{folder.FullName}: загрузка {done+1:N0}–{Math.Min(uids.Count,done+chunk.Length):N0} / {uids.Count:N0}",idleTimeoutMilliseconds);
                        if(received.Count!=chunk.Length){errors+=chunk.Length-received.Count;store.Log("Сервер не вернул часть запрошенных UID.");}
                    }
                    await NetVoid("Закрытие папки",t=>folder.CloseAsync(false,t));
                }
                catch(OperationCanceledException) { throw; }
                catch(Exception ex) when(IsTransient(ex))
                {
                    store.Log($"IMAP, папка {folder.FullName}: {ex.GetType().Name}. Загрузка прервана.");
                    throw;
                }
                catch(Exception ex) when(client.IsConnected) { errors++; store.Log($"Папка {folder.FullName}: {ex.Message}"); }
            }
            await NetVoid("Завершение IMAP",t=>client.DisconnectAsync(true,t));
        }
        store.Optimize(); return new(added,skipped,errors);
    }
}
