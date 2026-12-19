using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace MailArchive;

// Loopback-only TLS fixtures; production clients retain normal certificate validation.
internal static class ProtocolTests
{
    public static async Task Run(ArchiveStore store,Action<bool,string> assert)
    {
        await NetworkTests.Run(assert);
        var wire=Encoding.UTF8.GetBytes("From: Test <test@example.test>\r\nTo: Local <local@example.test>\r\nSubject: Protocol fixture\r\nDate: Thu, 05 Nov 2026 12:00:00 +0000\r\nMessage-Id: <fixture@example.test>\r\nContent-Type: text/plain; charset=utf-8\r\n\r\nNetwork fixture.\r\n");
        using var rsa=RSA.Create(2048);var request=new CertificateRequest("CN=localhost",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);using var generated=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(1));
        using var certificate=X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx),"",X509KeyStorageFlags.Exportable);
        foreach(var protocol in new[]{"IMAP","POP3"})
        {
            var log=new List<string>();var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var server=Task.Run(async()=>
            {
                for(int connection=0;connection<(protocol=="IMAP"?4:2);connection++)
                {
                    using var socket=await listener.AcceptTcpClientAsync(timeout.Token);using var tls=new SslStream(socket.GetStream(),false);await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions{ServerCertificate=certificate,EnabledSslProtocols=SslProtocols.Tls12},timeout.Token);
                    using var reader=new StreamReader(tls,Encoding.ASCII,false,1024,true);
                    async Task Send(string text){await tls.WriteAsync(Encoding.ASCII.GetBytes(text+"\r\n"),timeout.Token);await tls.FlushAsync(timeout.Token);}
                    await Send(protocol=="IMAP"?"* OK Local test fixture":"+OK Local test fixture");
                    while(await reader.ReadLineAsync(timeout.Token) is {} line)
                    {
                        log.Add(line);var parts=line.Split(' ',2);var tag=parts[0];var command=parts.Length>1?parts[1]:"";
                        if(protocol=="POP3")
                        {
                            switch(tag.ToUpperInvariant())
                            {
                                case "CAPA":await Send("+OK\r\nUSER\r\nUIDL\r\n.");break;
                                case "USER":case "PASS":await Send("+OK");break;
                                case "STAT":await Send($"+OK 1 {wire.Length}");break;
                                case "UIDL":await Send("+OK\r\n1 stable-fixture-id\r\n.");break;
                                case "LIST":await Send($"+OK\r\n1 {wire.Length}\r\n.");break;
                                case "RETR":await Send("+OK");await tls.WriteAsync(wire,timeout.Token);await Send(".");break;
                                case "QUIT":await Send("+OK");goto Disconnected;
                                default:await Send("-ERR unsupported");break;
                            }
                        }
                        else
                        {
                            var upper=command.ToUpperInvariant();
                            if(upper.StartsWith("CAPABILITY"))await Send($"* CAPABILITY IMAP4rev1\r\n{tag} OK capability");
                            else if(upper.StartsWith("LOGIN"))await Send($"{tag} OK login");
                            else if(upper.StartsWith("LIST"))
                            {
                                if(command.EndsWith("\"\""))await Send("* LIST (\\Noselect) \"/\" \"\"");
                                else if(command.Contains("Projects/",StringComparison.Ordinal)&&!command.Contains("2026/",StringComparison.Ordinal))await Send("* LIST (\\HasNoChildren) \"/\" \"Projects/2026\"");
                                else if(!command.Contains("INBOX/",StringComparison.Ordinal)&&!command.Contains("2026/",StringComparison.Ordinal))await Send("* LIST (\\HasNoChildren) \"/\" \"INBOX\"\r\n* LIST (\\Noselect \\HasChildren) \"/\" \"Projects\"\r\n* LIST (\\HasNoChildren) \"/\" \"Projects/2026\"");
                                await Send($"{tag} OK list");
                            }
                            else if(upper.StartsWith("EXAMINE"))await Send($"* FLAGS (\\Seen)\r\n* 1 EXISTS\r\n* 0 RECENT\r\n* OK [UIDVALIDITY 42] stable\r\n* OK [UIDNEXT 2] next\r\n{tag} OK [READ-ONLY] examined");
                            else if(upper.StartsWith("UID SEARCH"))await Send($"* SEARCH 1\r\n{tag} OK search");
                            else if(upper.StartsWith("UID FETCH"))
                            {
                                if(connection==0){await reader.ReadLineAsync(timeout.Token);break;}
                                if(connection==1 && log.Count(x=>x.Contains("UID FETCH"))==3)
                                {
                                    await Send($"{tag} NO problems with connection");
                                    continue;
                                }
                                await Send($"* 1 FETCH (UID 1 BODY[] {{{wire.Length}}}");await tls.WriteAsync(wire,timeout.Token);await Send(")");await Send($"{tag} OK fetch");
                            }
                            else if(upper.StartsWith("LOGOUT")){await Send($"* BYE\r\n{tag} OK logout");break;}
                            else if(upper is "UNSELECT" or "CLOSE" or "NOOP")await Send($"{tag} OK");
                            else await Send($"{tag} BAD unsupported");
                        }
                    }
                    Disconnected:;
                }
            },timeout.Token);
            try
            {
                // Учебный сервер слушает IPv4; DNS и перебор IPv6 не участвуют в проверке протокола.
                var id=store.SaveAccount(new(0,"Fixture "+protocol,protocol,"127.0.0.1",port,"SSL/TLS","test",Account.Protect("fixture-password")));var account=store.Accounts().Single(a=>a.Id==id);
                // Ограничения простоя отдельно проверяет NetworkTests; TLS на CI получает время на инициализацию.
                var sync=new SyncService(store,(_,_,_,_)=>true,idleTimeoutMilliseconds:5000,maxAttempts:2);var p=new Progress<JobProgress>();
                var first=await sync.Run(account,p,timeout.Token);var second=await sync.Run(account,p,timeout.Token);await server;
                assert(first.Added==(protocol=="IMAP"?2:1)&&first.Errors==0,protocol+": TLS-подключение и загрузка писем");
                assert(second.Added==0&&second.Skipped==(protocol=="IMAP"?2:1),protocol+": повторная синхронизация пропускает сохранённые UID");
                assert(!log.Any(s=>s.StartsWith("DELE",StringComparison.OrdinalIgnoreCase)||s.Contains(" STORE ",StringComparison.OrdinalIgnoreCase)||s.Contains(" SELECT ",StringComparison.OrdinalIgnoreCase)||s.Contains("EXPUNGE",StringComparison.OrdinalIgnoreCase)),protocol+": нет удаления или изменения писем на сервере");
                if(protocol=="IMAP")assert(log.Count(x=>x.Contains("UID FETCH"))==4,"IMAP: после тайм-аута и NO повторяется только недополученное письмо");
                if(protocol=="IMAP")assert(store.Folders().Any(f=>f.AccountId==id&&f.Path=="Projects/2026"),"IMAP: структура вложенных папок");
            }
            finally{timeout.Cancel();listener.Stop();if(server.IsFaulted)log.Add("SERVER ERROR: "+server.Exception);await File.WriteAllLinesAsync(Path.Combine(store.Root,protocol+"-test-wire.log"),log.Select(s=>s.Contains("LOGIN",StringComparison.OrdinalIgnoreCase)||s.StartsWith("PASS",StringComparison.OrdinalIgnoreCase)?"[authentication redacted]":s));}
        }
    }
}
