using System.Diagnostics;
using System.Text;
using MimeKit;

namespace MailArchive;

internal static class SelfTest
{
    public static void Run(string[] args)
    {
        var index=Array.IndexOf(args,"--self-test");
        var root=index+1<args.Length?Path.GetFullPath(args[index+1]):Path.Combine(Path.GetTempPath(),"MailArchiveTest-"+Guid.NewGuid());
        Directory.CreateDirectory(root);var report=new List<string>();
        void Assert(bool condition,string message){if(!condition)throw new Exception("FAIL: "+message);report.Add("PASS: "+message);File.WriteAllLines(Path.Combine(root,"test-results.txt"),report);}
        try
        {
            using var store=new ArchiveStore(Path.Combine(root,"archive"));
            var a=store.SaveAccount(new(0,"Тестовый ящик","Локальный","",993,"SSL/TLS","",""));
            var b=store.SaveAccount(new(0,"Другой ящик","Локальный","",993,"SSL/TLS","",""));
            var folder=store.FolderId(a,"Входящие/Договоры"); var f2=store.FolderId(b,"Входящие");
            using var msg=new MimeMessage();msg.From.Add(new MailboxAddress("Алёна Ёлкина","alena@example.test"));msg.To.Add(new MailboxAddress("Получатель","user@example.test"));msg.Subject="Счёт за ноябрь";msg.Date=new DateTimeOffset(2026,11,5,15,30,0,TimeSpan.FromHours(3));
            var builder=new BodyBuilder{TextBody="Оплата договора. Уникальный маркер: жирафоконструктор."};var attachment=Encoding.UTF8.GetBytes("Тестовое вложение\r\n12345");builder.Attachments.Add("счёт.txt",attachment);msg.Body=builder.ToMessageBody();
            Assert(store.AddMessage(a,folder,"imap:1:1",msg,default),"Сохранение MIME с русской темой и вложением");
            Assert(!store.AddMessage(a,folder,"imap:1:1",msg,default),"Повторный UID не создаёт дубликат");
            Assert(store.AddMessage(b,f2,"imap:1:1",msg,default),"Одинаковые UID разных ящиков независимы");
            SearchFilter Filter(string q="",string sender="",string subject="",bool at=false,DateTime? from=null,DateTime? to=null,long? account=null)=>new(account,null,q,sender,subject,at,from,to);
            var match=store.Search(Filter("жирафок",account:a),0);
            Assert(match.Count==1,"Полнотекстовый поиск по русскому префиксу и ящику");
            Assert(store.Search(Filter(sender:"АЛЁНА",subject:"НОЯБРЬ",at:true,from:new(2026,11,5),to:new(2026,11,5),account:a),0).Count==1,"Совместный поиск: отправитель, тема, вложения, включительная дата");
            Assert(store.Search(Filter(from:new(2026,11,6),account:a),0).Count==0,"Фильтр даты исключает предыдущий день");
            Assert(store.Search(Filter("\" OR * : () -"),0).Count==0,"Спецсимволы поиска не исполняют выражение FTS");
            var detail=store.Detail(match.Rows[0].Id);var extracted=Path.Combine(root,"attachment.txt");store.SaveAttachment(detail,0,extracted);
            Assert(File.ReadAllBytes(extracted).SequenceEqual(attachment),"Вложение сохраняется без изменения байтов");
            var inputDir=Path.Combine(root,"input");Directory.CreateDirectory(Path.Combine(inputDir,"Inbox.sbd","Клиенты"));var eml=Path.Combine(inputDir,"Inbox.sbd","Клиенты","mail.eml");msg.WriteTo(eml);
            var mbox=Path.Combine(inputDir,"Inbox");using(var output=File.Create(mbox))for(int i=0;i<2;i++){output.Write(Encoding.ASCII.GetBytes("From sender@example.test Thu Nov 05 12:30:00 2026\n"));using var part=MimeMessage.Load(eml);part.Subject="MBOX номер "+i;part.WriteTo(output);output.WriteByte(10);}
            var importer=new ImportService(store);var progress=new Progress<JobProgress>();
            var imported=importer.Files(a,[inputDir],true,progress,default);Assert(imported.Added==3&&imported.Errors==0,"Импорт EML и MBOX со структурой Thunderbird .sbd");
            imported=importer.Files(a,[inputDir],true,progress,default);Assert(imported.Added==0&&imported.Skipped==3,"Повторный импорт MBOX/EML не создаёт дубликаты");
            Assert(store.Folders().Any(f=>f.Path=="Импорт/Inbox/Клиенты"),"Сохранение вложенных папок Thunderbird");
            using(var cancelled=new CancellationTokenSource()){cancelled.Cancel();try{importer.Files(a,[inputDir],true,progress,cancelled.Token);Assert(false,"Отмена");}catch(OperationCanceledException){Assert(true,"Отмена импорта");}}
            Assert(Account.Protect("тест-пароля").Length>0 && new Account(0,"","","",1,"","",Account.Protect("тест-пароля")).Password=="тест-пароля","Переносимое хранение пароля без ключа Windows");
            ProtocolTests.Run(store,Assert).GetAwaiter().GetResult();
            var fixtureArg=Array.IndexOf(args,"--fixtures");
            if(fixtureArg>=0&&fixtureArg+1<args.Length)
            {
                var fixtures=Directory.GetFiles(args[fixtureArg+1],"*.msg");
                var importedMsg=importer.Files(a,fixtures,true,progress,default);Assert(importedMsg.Added==fixtures.Length&&importedMsg.Errors==0,"Импорт Outlook MSG: текст, RTF, вложенное письмо");
                importedMsg=importer.Files(a,fixtures,true,progress,default);Assert(importedMsg.Added==0&&importedMsg.Skipped==fixtures.Length,"Повторный импорт MSG без дубликатов");
                var msgRows=store.Search(new(a,store.FolderId(a,"Импорт/Письма"),"","","",false,null,null),0);
                Assert(msgRows.Rows.All(r=>store.OriginalMsg(r.Id)!=null),"Сохранение исходных MSG рядом с MIME-копиями");
            }
            var watch=Stopwatch.StartNew(); var bulk=store.FolderId(a,"Нагрузочный тест");
            for(int i=0;i<18000;i++)
            {
                using var mail=new MimeMessage();mail.From.Add(new MailboxAddress("Отправитель "+i%50,$"sender{i%50}@example.test"));mail.To.Add(new MailboxAddress("Архив","user@example.test"));mail.Subject=$"Документ {i} квартал {i%4}";mail.Date=new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero).AddMinutes(i);mail.Body=new TextPart("plain"){Text=$"Рабочее письмо {i}. Проверка индекса архива. "+(i%100==0?"контрольныймаркер":"обычный текст")};store.AddMessage(a,bulk,"load:"+i,mail,default);
            }
            report.Add($"INFO: импорт 18000 писем: {watch.Elapsed.TotalSeconds:F2} s");File.WriteAllLines(Path.Combine(root,"test-results.txt"),report);
            watch.Restart();var result=store.Search(Filter("контрольныймаркер",account:a),0);watch.Stop();
            Assert(result.Count==180&&result.Rows.Count==150,"Полнотекстовый поиск и пагинация на 18000 письмах");report.Add($"INFO: полнотекстовый поиск: {watch.Elapsed.TotalMilliseconds:F1} ms");
            var second=store.Search(Filter("контрольныймаркер",account:a),1);Assert(second.Rows.Count==30&&!result.Rows.Select(r=>r.Id).Intersect(second.Rows.Select(r=>r.Id)).Any(),"Страницы не пересекаются, сортировка стабильна");
            watch.Restart();result=store.Search(Filter(sender:"sender12@",subject:"квартал",account:a),0);watch.Stop();Assert(result.Count==360,"Поиск по отправителю и теме на 18000 письмах");report.Add($"INFO: фильтры отправителя и темы: {watch.Elapsed.TotalMilliseconds:F1} ms");
            using(var db=store.Open()){using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA integrity_check";Assert((string)cmd.ExecuteScalar()! =="ok","Целостность SQLite после импорта");cmd.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";cmd.ExecuteNonQuery();Assert(true,"Целостность полнотекстового индекса");}
            report.Add("ALL TESTS PASSED");File.WriteAllLines(Path.Combine(root,"test-results.txt"),report);Environment.ExitCode=0;
        }
        catch(Exception ex){report.Add(ex.ToString());File.WriteAllLines(Path.Combine(root,"test-results.txt"),report);Environment.ExitCode=1;}
    }
}
