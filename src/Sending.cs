using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace MailArchive;

public sealed class SendingService(ArchiveStore store)
{
    public static MimeMessage Build(Account account,SenderSettings settings,MailDraft draft)
    {
        if(account.Protocol=="Локальный"||account.Id!=draft.AccountId||settings.AccountId!=account.Id)throw new InvalidOperationException("Выберите почтовый ящик отправителя.");
        if(!MailboxAddress.TryParse(settings.FromAddress,out var sender)||sender.Address!=settings.FromAddress.Trim()||!sender.Address.Contains('@'))throw new ArgumentException("Проверьте email отправителя в настройках SMTP.");
        var message=new MimeMessage{Subject=draft.Subject,Date=DateTimeOffset.Now,MessageId=MimeUtils.GenerateMessageId()};
        if(settings.DisplayName.IndexOfAny(['\r','\n'])>=0||settings.FromAddress.IndexOfAny(['\r','\n'])>=0)throw new ArgumentException("Недопустимый заголовок отправителя.");
        message.From.Add(new MailboxAddress(settings.DisplayName,settings.FromAddress));
        void Add(string value,InternetAddressList list){if(string.IsNullOrWhiteSpace(value))return;if(value.IndexOfAny(['\r','\n'])>=0||!InternetAddressList.TryParse(value.Replace(';',','),out var addresses)||!addresses.Mailboxes.Any())throw new ArgumentException("Проверьте email получателей.");foreach(var address in addresses.Mailboxes){if(!address.Address.Contains('@'))throw new ArgumentException("Нужен полный email получателя.");list.Add(address);}}
        Add(draft.To,message.To);Add(draft.Cc,message.Cc);Add(draft.Bcc,message.Bcc);
        if(message.To.Count+message.Cc.Count+message.Bcc.Count==0)throw new ArgumentException("Укажите получателя.");
        if(draft.Subject.IndexOfAny(['\r','\n'])>=0)throw new ArgumentException("Тема должна быть в одну строку.");
        var text=draft.Body+(draft.Signature&&!string.IsNullOrWhiteSpace(settings.Signature)?"\r\n\r\n-- \r\n"+settings.Signature:"");
        var builder=new BodyBuilder{TextBody=text,HtmlBody="<!doctype html><html><body><div style=\"white-space:pre-wrap;font-family:Arial,sans-serif\">"+System.Net.WebUtility.HtmlEncode(text)+"</div></body></html>"};
        long total=0;foreach(var file in draft.Attachments){var info=new FileInfo(file);if(!info.Exists)throw new FileNotFoundException("Вложение отсутствует: "+info.Name);total+=info.Length;if(total>50*1024*1024)throw new ArgumentException("Общий размер вложений превышает 50 МБ.");builder.Attachments.Add(info.Name,File.ReadAllBytes(file));}
        message.Body=builder.ToMessageBody();return message;
    }
    public async Task Send(MailDraft draft,CancellationToken ct,Func<SmtpClient>? clientFactory=null)
    {
        var account=store.Accounts().Single(a=>a.Id==draft.AccountId);var settings=store.Sender(account.Id);using var message=Build(account,settings,draft);
        if(settings.SmtpSecurity is not ("SSL/TLS" or "STARTTLS"))throw new InvalidOperationException("SMTP требует TLS.");
        var id=store.SaveDraft(draft with{Status="draft"});store.ClaimDraft(id);using var client=clientFactory?.Invoke()??new SmtpClient();client.Timeout=45000;client.SslProtocols=System.Security.Authentication.SslProtocols.Tls12|System.Security.Authentication.SslProtocols.Tls13;
        var sendStarted=false;var accepted=false;
        try
        {
            await client.ConnectAsync(settings.SmtpHost,settings.SmtpPort,settings.SmtpSecurity=="SSL/TLS"?SecureSocketOptions.SslOnConnect:SecureSocketOptions.StartTls,ct);
            await client.AuthenticateAsync(settings.SmtpLogin,string.IsNullOrEmpty(settings.SmtpSecret)?account.Password:new Account(0,"","","",1,"","",settings.SmtpSecret).Password,ct);
            store.DraftStatus(id,"sending");sendStarted=true;
            // Send exactly once. A dropped connection after DATA has an ambiguous outcome.
            await client.SendAsync(message,ct);accepted=true;store.DraftStatus(id,"sent");
            var folder=store.FolderId(account.Id,"@local/sent");using(var db=store.Open()){using var c=db.CreateCommand();c.CommandText="UPDATE folders SET is_local=1,display_name='Отправленные (клиент)' WHERE id=$i";c.Parameters.AddWithValue("$i",folder);c.ExecuteNonQuery();}
            store.AddMessage(account.Id,folder,"sent:"+message.MessageId,message,CancellationToken.None);
            using(var db=store.Open()){using var c=db.CreateCommand();c.CommandText="UPDATE folders SET is_local=1,display_name='Локальные папки' WHERE account_id=$a AND path='@local';SELECT id FROM messages WHERE folder_id=$f AND source_key=$k";c.Parameters.AddWithValue("$a",account.Id);c.Parameters.AddWithValue("$f",folder);c.Parameters.AddWithValue("$k","sent:"+message.MessageId);var sentId=c.ExecuteScalar();if(sentId is long value)store.SetReadState([value],true);}
            try{await client.DisconnectAsync(true,CancellationToken.None);}catch{}
        }
        catch(Exception ex)
        {
            if(accepted)throw new InvalidOperationException("SMTP подтвердил отправку. Не отправляйте письмо повторно: локальную копию не удалось полностью сохранить.",ex);
            store.DraftStatus(id,sendStarted?"unknown":"failed");
            if(sendStarted)throw new InvalidOperationException("Связь прервалась во время отправки. Сервер мог принять письмо. Проверьте доставку перед повторной отправкой; автоматического повтора нет.",ex);
            throw new InvalidOperationException("Отправка не началась. Проверьте SMTP-сервер, TLS и пароль. Черновик сохранён.",ex);
        }
    }
}
