using MimeKit;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MailArchive;

public sealed class ImportService(ArchiveStore store)
{
    public JobResult Files(long account,IEnumerable<string> paths,bool recursive,IProgress<JobProgress> progress,CancellationToken ct)
    {
        int added=0,skipped=0,errors=0,seen=0;
        void Import(string file,string folderPath)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var ext=Path.GetExtension(file).ToLowerInvariant();
                if(ext is ".msf" or ".dat" or ".sqlite" or ".json" or ".ini" or ".log") return;
                if(ext is not (".eml" or ".mbox" or ".mbx" or ".msg" or "")) return;
                if(new FileInfo(file).Length==0) return;
                var folder=store.FolderId(account,folderPath);
                using var input=File.OpenRead(file);
                if(ext==".msg")
                {
                    var key="msg:"+Convert.ToHexString(SHA256.HashData(input)); input.Position=0;
                    using var converted=ReadMsg(input);
                    if(store.AddMessage(account,folder,key,converted,ct)) added++; else skipped++; store.SaveOriginalMsg(folder,key,file);seen++;
                }
                else
                {
                    var header=new byte[5]; var n=input.Read(header); input.Position=0;
                    var mbox=ext is ".mbox" or ".mbx" || (n==5 && Encoding.ASCII.GetString(header)=="From ");
                    if(!mbox) { if(store.AddFile(account,folder,null,file,ct)) added++; else skipped++; seen++; }
                    else
                    {
                        var parser=new MimeParser(input,MimeFormat.Mbox);
                        while(!parser.IsEndOfStream)
                        {
                            ct.ThrowIfCancellationRequested(); using var message=parser.ParseMessage(ct);
                            if(store.AddMessage(account,folder,null,message,ct)) added++; else skipped++; seen++;
                            if(seen%20==0) progress.Report(new($"Импорт: {seen:N0} писем · {Path.GetFileName(file)}"));
                        }
                    }
                }
                progress.Report(new($"Импорт: {seen:N0} писем · новых {added:N0} · {Path.GetFileName(file)}"));
            }
            catch(OperationCanceledException) { throw; }
            catch(Exception ex) { errors++; store.Log($"Импорт {file}: {ex.Message}"); }
        }
        void Walk(string directory,string prefix)
        {
            ct.ThrowIfCancellationRequested();
            foreach(var file in Directory.EnumerateFiles(directory))
            {
                var ext=Path.GetExtension(file).ToLowerInvariant();
                var folder=ext is ".mbox" or ".mbx" or ""?Join(prefix,Path.GetFileNameWithoutExtension(file)):prefix;
                Import(file,folder);
            }
            foreach(var sub in Directory.EnumerateDirectories(directory))
            {
                if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)!=0) continue;
                var name=Path.GetFileName(sub); if(name.EndsWith(".mozmsgs",StringComparison.OrdinalIgnoreCase)) continue;
                if(name.EndsWith(".sbd",StringComparison.OrdinalIgnoreCase)) name=name[..^4];
                Walk(sub,Join(prefix,name));
            }
        }
        foreach(var path in paths)
        {
            ct.ThrowIfCancellationRequested();
            if(Directory.Exists(path)) Walk(path,"Импорт");
            else Import(path,Join("Импорт",Path.GetExtension(path).ToLowerInvariant() is ".mbox" or ".mbx" or ""?Path.GetFileNameWithoutExtension(path):"Письма"));
        }
        store.Optimize(); return new(added,skipped,errors);
    }
    static string Join(string a,string b)=>string.IsNullOrEmpty(a)?b:a+"/"+b;
    static string ValidAddress(string? s)=>MailboxAddress.TryParse(s,out var parsed)?parsed.Address:"unknown@local.invalid";
    static MimeMessage ReadMsg(Stream input)
    {
        using var msg=new MsgReader.Outlook.Storage.Message(input);
        var converted=new MimeMessage();
        try
        {
            converted.Subject=msg.Subject??"";
            converted.From.Add(new MailboxAddress(msg.Sender?.DisplayName??"",ValidAddress(msg.Sender?.Email)));
            foreach(var recipient in msg.Recipients) converted.To.Add(new MailboxAddress(recipient.DisplayName??"",ValidAddress(recipient.Email)));
            converted.Date=msg.SentOn??DateTimeOffset.UnixEpoch;
            var builder=new BodyBuilder { TextBody=msg.BodyText,HtmlBody=msg.BodyHtml };
            foreach(var attachment in msg.Attachments)
            {
                if(attachment is MsgReader.Outlook.Storage.Attachment a) builder.Attachments.Add(a.FileName??"вложение",a.Data);
                else if(attachment is MsgReader.Outlook.Storage.Message embedded) { using var memory=new MemoryStream(); embedded.Save(memory); builder.Attachments.Add((embedded.Subject??"письмо")+".msg",memory.ToArray()); }
            }
            converted.Body=builder.ToMessageBody(); return converted;
        }
        catch { converted.Dispose(); throw; }
    }

    public Task<JobResult> Pst(long account,string filename,IProgress<JobProgress> progress,CancellationToken ct)
    {
        var tcs=new TaskCompletionSource<JobResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread=new Thread(()=>
        {
            object? app=null,session=null,pstStore=null,root=null; string? copy=null; bool attached=false;
            try
            {
                var type=Type.GetTypeFromProgID("Outlook.Application") ?? throw new InvalidOperationException("Для PST нужен установленный классический Microsoft Outlook. Либо экспортируйте письма в EML/MBOX.");
                ct.ThrowIfCancellationRequested(); progress.Report(new("Создание рабочей копии PST (исходный файл не изменяется)…"));
                copy=Path.Combine(store.Root,"staging",Guid.NewGuid()+".pst");
                using(var input=File.OpenRead(filename)) using(var output=File.Create(copy))
                { var buffer=new byte[1024*1024]; int read; while((read=input.Read(buffer))>0) { ct.ThrowIfCancellationRequested(); output.Write(buffer,0,read); } }
                app=Activator.CreateInstance(type)!; session=((dynamic)app).GetNamespace("MAPI"); ((dynamic)session).AddStore(copy); attached=true;
                object stores=((dynamic)session).Stores;
                try { for(int i=1;i<=((dynamic)stores).Count;i++) { object s=((dynamic)stores).Item(i); if(string.Equals((string)((dynamic)s).FilePath,copy,StringComparison.OrdinalIgnoreCase)) { pstStore=s; break; } Release(s); } } finally { Release(stores); }
                if(pstStore==null) throw new InvalidOperationException("Outlook не открыл PST.");
                root=((dynamic)pstStore).GetRootFolder(); int added=0,skipped=0,errors=0,seen=0;
                void Walk(object folder,string path)
                {
                    ct.ThrowIfCancellationRequested(); var id=store.FolderId(account,path); var known=store.SourceKeys(id); object items=((dynamic)folder).Items;
                    try
                    {
                        for(int i=1;i<=((dynamic)items).Count;i++)
                        {
                            ct.ThrowIfCancellationRequested(); object? item=null; string? temp=null;
                            try
                            {
                                item=((dynamic)items).Item(i); if((int)((dynamic)item).Class!=43) continue;
                                var key="pst:"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(filename))))+":"+(string)((dynamic)item).EntryID;
                                if(known.Contains(key)) { skipped++; continue; }
                                temp=Path.Combine(store.Root,"staging",Guid.NewGuid()+".msg"); ((dynamic)item).SaveAs(temp,9);
                                using var msgInput=File.OpenRead(temp); using var converted=ReadMsg(msgInput);
                                if(store.AddMessage(account,id,key,converted,ct)) added++; else skipped++;store.SaveOriginalMsg(id,key,temp);
                            }
                            catch(OperationCanceledException) { throw; }
                            catch(Exception ex) { errors++; store.Log($"PST {path}, элемент {i}: {ex.Message}"); }
                            finally { Release(item); if(temp!=null && File.Exists(temp)) File.Delete(temp); }
                            seen++; progress.Report(new($"PST: {path} · обработано {seen:N0} · новых {added:N0}"));
                        }
                    }
                    finally { Release(items); }
                    object children=((dynamic)folder).Folders;
                    try { for(int i=1;i<=((dynamic)children).Count;i++) { object child=((dynamic)children).Item(i); try { Walk(child,path+"/"+(string)((dynamic)child).Name); } finally { Release(child); } } } finally { Release(children); }
                }
                Walk(root,"Outlook/"+Path.GetFileNameWithoutExtension(filename)); tcs.TrySetResult(new(added,skipped,errors));
            }
            catch(OperationCanceledException) { tcs.TrySetCanceled(ct); }
            catch(Exception ex) { tcs.TrySetException(ex); }
            finally
            {
                if(attached && session!=null && root!=null) { try { ((dynamic)session).RemoveStore(root); } catch { } }
                Release(root); Release(pstStore); Release(session); Release(app);
                if(copy!=null) { try { File.Delete(copy); } catch { } }
            }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.IsBackground=true; thread.Start(); return tcs.Task;
    }
    static void Release(object? value) { if(value!=null && Marshal.IsComObject(value)) Marshal.FinalReleaseComObject(value); }
}
