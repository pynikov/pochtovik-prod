using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace MailArchive;

internal static class CleanupTests
{
    public static async Task Run(string destination)
    {
        Directory.CreateDirectory(destination);var report=new List<string>();void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"cleanup-tests.txt"),report);}
        using var rsa=RSA.Create(2048);var request=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);using var generated=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(1));using var cert=X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx),"",X509KeyStorageFlags.Exportable);
        var original=Encoding.UTF8.GetBytes("From: Test <test@example.test>\r\nTo: Me <me@example.test>\r\nSubject: Cleanup fixture\r\nDate: Thu, 05 Nov 2026 12:00:00 +0000\r\nMessage-Id: <saved@example.test>\r\nContent-Type: text/plain; charset=utf-8\r\n\r\nSaved message.\r\n");
        foreach(var mismatch in new[]{false,true})
        {
            using var store=new ArchiveStore(Path.Combine(destination,mismatch?"mismatch":"success","Архив"));var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;using var stop=new CancellationTokenSource(TimeSpan.FromSeconds(60));var present=new HashSet<uint>{1,2};var deleted=new HashSet<uint>();var writes=new List<string>();
            var server=Task.Run(async()=>
            {
                while(!stop.IsCancellationRequested)
                {
                    using var socket=await listener.AcceptTcpClientAsync(stop.Token);using var tls=new SslStream(socket.GetStream(),false);await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=cert,EnabledSslProtocols=SslProtocols.Tls12},stop.Token);using var reader=new StreamReader(tls,Encoding.ASCII,false,4096,true);
                    async Task Send(string s){await tls.WriteAsync(Encoding.ASCII.GetBytes(s+"\r\n"),stop.Token);await tls.FlushAsync(stop.Token);}await Send("* OK local cleanup fixture");
                    while(await reader.ReadLineAsync(stop.Token) is {} line)
                    {
                        var split=line.Split(' ',2);var tag=split[0];var command=split[1];var upper=command.ToUpperInvariant();
                        if(upper.StartsWith("CAPABILITY"))await Send($"* CAPABILITY IMAP4rev1 UIDPLUS UNSELECT\r\n{tag} OK");
                        else if(upper.StartsWith("LOGIN"))await Send($"{tag} OK");
                        else if(upper.StartsWith("LIST")){await Send(command.EndsWith("\"\"")?"* LIST (\\Noselect) \"/\" \"\"":"* LIST (\\HasNoChildren) \"/\" \"INBOX\"");await Send($"{tag} OK");}
                        else if(upper.StartsWith("EXAMINE")||upper.StartsWith("SELECT"))await Send($"* FLAGS (\\Seen \\Deleted)\r\n* {present.Count} EXISTS\r\n* 0 RECENT\r\n* OK [UIDVALIDITY 42]\r\n* OK [UIDNEXT 3]\r\n{tag} OK [{(upper.StartsWith("SELECT")?"READ-WRITE":"READ-ONLY")}] opened");
                        else if(upper.StartsWith("UID SEARCH"))await Send("* SEARCH"+(present.Count>0?" "+string.Join(' ',present.Order()):"")+$"\r\n{tag} OK");
                        else if(upper.StartsWith("UID FETCH"))
                        {
                            var set=command.Split(' ')[2];var ids=set.Split(',').SelectMany(s=>s.Contains(':')?Enumerable.Range(int.Parse(s.Split(':')[0]),int.Parse(s.Split(':')[1])-int.Parse(s.Split(':')[0])+1).Select(x=>(uint)x):[uint.Parse(s)]).ToList();
                            foreach(var uid in ids.Where(present.Contains))
                            {
                                if(upper.Contains("RFC822.SIZE"))await Send($"* {uid} FETCH (UID {uid} RFC822.SIZE {original.Length+1})");
                                else{var wire=mismatch?Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(original).Replace("Saved message.","Changed message.")):original;await Send($"* {uid} FETCH (UID {uid} BODY[] {{{wire.Length}}}");await tls.WriteAsync(wire,stop.Token);await Send(")");}
                            }
                            await Send($"{tag} OK");
                        }
                        else if(upper.StartsWith("UID STORE")){writes.Add(command);foreach(var number in command.Split(' ')[2].Split(',')){var id=uint.Parse(number);deleted.Add(id);}await Send($"{tag} OK");}
                        else if(upper.StartsWith("UID EXPUNGE")){writes.Add(command);foreach(var id in deleted.ToArray()){present.Remove(id);deleted.Remove(id);await Send("* 1 EXPUNGE");}await Send($"{tag} OK");}
                        else if(upper.StartsWith("LOGOUT")){await Send($"* BYE\r\n{tag} OK");break;}
                        else if(upper is "UNSELECT" or "CLOSE" or "NOOP")await Send($"{tag} OK");
                        else await Send($"{tag} BAD unsupported");
                    }
                }
            },stop.Token);
            try
            {
                var id=store.SaveAccount(new(0,"Cleanup test","IMAP","localhost",port,"SSL/TLS","test",Account.Protect("test")));var folder=store.FolderId(id,"INBOX");using(var stream=new MemoryStream(original))await store.AddStream(id,folder,"imap:42:1",stream,stop.Token);
                var service=new ServerCleanupService((_,_,_,_)=>true);bool rejected=false;int removed=0;try{removed=await service.RunAsync(store,store.Accounts().Single(),new Progress<JobProgress>(),stop.Token);}catch(InvalidOperationException)when(mismatch){rejected=true;}
                var backupRoot=Path.Combine(Directory.GetParent(store.Root)!.FullName,"Резервные копии");
                Check(!Directory.Exists(backupRoot),"Download and cleanup creates no backup directory");
                if(!mismatch)
                {
                    var copy=service.CreateBackup(store,new Progress<JobProgress>(),stop.Token);
                    using var restored=new ArchiveStore(Path.Combine(copy,"Архив"));
                    Check(restored.SourceKeys(folder).SetEquals(store.SourceKeys(folder)),"Manual backup retains saved messages");
                    Check(File.Exists(MailboxFiles.FilePath(restored,id)),"Manual backup includes mailbox file");
                }
                if(mismatch){Check(rejected,"Different server content blocks deletion");Check(writes.Count==0&&present.Count==2,"Mismatch never sends STORE/EXPUNGE");}
                else{Check(removed==1,"Only saved UID is removed");Check(present.SetEquals([2u]),"Unarchived server message remains");Check(writes.All(s=>!s.Split(' ')[2].Contains('2')),"Deletion commands do not target a new UID");Check(store.SourceKeys(folder).Contains("imap:42:1"),"Saved local message survives cleanup and resync");Check(store.SourceKeys(folder).Contains("imap:42:2"),"Resync downloads new mail without deleting it");}
            }
            finally{stop.Cancel();listener.Stop();try{await server;}catch(OperationCanceledException){}catch(SocketException){}}
        }
        report.Add("ALL CLEANUP TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"cleanup-tests.txt"),report);
    }
}
