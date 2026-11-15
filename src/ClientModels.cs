namespace MailArchive;

public sealed record SenderSettings(long AccountId,string DisplayName,string FromAddress,string SmtpHost,int SmtpPort,string SmtpSecurity,string SmtpLogin,string SmtpSecret,string Signature)
{
    public static SenderSettings Default(Account a)=>new(a.Id,"",a.Login,a.Host.StartsWith("imap.",StringComparison.OrdinalIgnoreCase)?"smtp."+a.Host[5..]:a.Host,a.Host.EndsWith("mail.ru",StringComparison.OrdinalIgnoreCase)?465:587,a.Host.EndsWith("mail.ru",StringComparison.OrdinalIgnoreCase)?"SSL/TLS":"STARTTLS",a.Login,"","");
}
public sealed record Contact(long Id,long? AccountId,string Name,string Email,string Notes)
{public override string ToString()=>string.IsNullOrWhiteSpace(Name)?Email:$"{Name} <{Email}>";}
public sealed record MailRule(long Id,long AccountId,string Kind,string Needle,long FolderId,bool Enabled)
{public string KindName=>Kind switch{"sender"=>"Отправитель — точный email","subject"=>"Тема — целиком",_=>"Тема содержит"};}
public sealed record MailDraft(long Id,long AccountId,string To,string Cc,string Bcc,string Subject,string Body,string[] Attachments,string Status,bool Signature=true);
public sealed record MailMark(bool Favorite,string Tags,string Color);
public sealed record PeriodCount(string Period,long Total,long Attachments);
public sealed record AnalyticsResult(long Total,long Unread,long Favorites,long Attachments,List<PeriodCount> Periods,List<KeyValuePair<string,long>> Senders);
