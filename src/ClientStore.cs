using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using MimeKit;

namespace MailArchive;

public sealed partial class ArchiveStore
{
    readonly ConcurrentDictionary<long,bool> ruleCache=new();
    static readonly string[] MarkColors=["","#FFF1C2","#DFF3E4","#DFECFF","#F1E4FF","#FFE2E2"];
    void InitializeClient()
    {
        using var db=Open();using var c=db.CreateCommand();c.CommandText="""
        CREATE TABLE IF NOT EXISTS client_preferences(key TEXT PRIMARY KEY,value TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS sender_settings(account_id INTEGER PRIMARY KEY REFERENCES accounts(id) ON DELETE CASCADE,display_name TEXT NOT NULL,from_address TEXT NOT NULL,smtp_host TEXT NOT NULL,smtp_port INTEGER NOT NULL,smtp_security TEXT NOT NULL,smtp_login TEXT NOT NULL,smtp_secret TEXT NOT NULL,signature TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS contacts(id INTEGER PRIMARY KEY,account_id INTEGER REFERENCES accounts(id) ON DELETE CASCADE,name TEXT NOT NULL,email TEXT NOT NULL,notes TEXT NOT NULL);
        CREATE INDEX IF NOT EXISTS ix_contacts_book ON contacts(account_id,email COLLATE NOCASE);
        CREATE TABLE IF NOT EXISTS message_marks(message_id INTEGER PRIMARY KEY REFERENCES messages(id) ON DELETE CASCADE,favorite INTEGER NOT NULL DEFAULT 0,tags TEXT NOT NULL DEFAULT '',color TEXT NOT NULL DEFAULT '');
        CREATE TABLE IF NOT EXISTS mail_rules(id INTEGER PRIMARY KEY,account_id INTEGER NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,kind TEXT NOT NULL,needle TEXT NOT NULL,folder_id INTEGER NOT NULL REFERENCES folders(id) ON DELETE CASCADE,enabled INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE IF NOT EXISTS drafts(id INTEGER PRIMARY KEY,account_id INTEGER NOT NULL REFERENCES accounts(id) ON DELETE CASCADE,recipients TEXT NOT NULL,cc TEXT NOT NULL,bcc TEXT NOT NULL,subject TEXT NOT NULL,body TEXT NOT NULL,attachments TEXT NOT NULL,status TEXT NOT NULL,updated INTEGER NOT NULL,include_signature INTEGER NOT NULL DEFAULT 1);
        CREATE TRIGGER IF NOT EXISTS revision_mark_insert AFTER INSERT ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_mark_update AFTER UPDATE ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=new.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        CREATE TRIGGER IF NOT EXISTS revision_mark_delete AFTER DELETE ON message_marks BEGIN INSERT INTO account_revisions SELECT account_id,1 FROM messages WHERE id=old.message_id ON CONFLICT(account_id) DO UPDATE SET revision=revision+1;END;
        PRAGMA user_version=5;
        """;c.ExecuteNonQuery();
    }
    public SenderSettings Sender(long account)
    {
        var a=Accounts().Single(x=>x.Id==account);using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT display_name,from_address,smtp_host,smtp_port,smtp_security,smtp_login,smtp_secret,signature FROM sender_settings WHERE account_id=$a";c.Parameters.AddWithValue("$a",account);using var r=c.ExecuteReader();return r.Read()?new(account,r.GetString(0),r.GetString(1),r.GetString(2),r.GetInt32(3),r.GetString(4),r.GetString(5),r.GetString(6),r.GetString(7)):SenderSettings.Default(a);
    }
    public void SaveSender(SenderSettings s)
    {
        if(WindowsPasswordProtection&&s.SmtpSecret.Length>0&&!s.SmtpSecret.StartsWith("dpapi:v1:",StringComparison.Ordinal))s=s with{SmtpSecret=Account.ProtectWindows(new Account(0,"","","",1,"","",s.SmtpSecret).Password)};
        if(!MailboxAddress.TryParse(s.FromAddress,out var address)||address.Address!=s.FromAddress.Trim()||s.FromAddress.IndexOfAny(['\r','\n'])>=0)throw new ArgumentException("Укажите один корректный email отправителя.");
        if(s.DisplayName.IndexOfAny(['\r','\n'])>=0||string.IsNullOrWhiteSpace(s.SmtpHost)||s.SmtpHost.Any(char.IsWhiteSpace)||s.SmtpHost.Contains('/')||s.SmtpPort is <1 or >65535||s.SmtpSecurity is not ("STARTTLS" or "SSL/TLS"))throw new ArgumentException("Проверьте SMTP-сервер, порт и обязательное TLS-шифрование.");
        using var db=Open();using var c=db.CreateCommand();c.CommandText="INSERT OR REPLACE INTO sender_settings VALUES($a,$n,$f,$h,$p,$s,$l,$k,$g)";c.Parameters.AddWithValue("$a",s.AccountId);c.Parameters.AddWithValue("$n",s.DisplayName.Trim());c.Parameters.AddWithValue("$f",s.FromAddress.Trim());c.Parameters.AddWithValue("$h",s.SmtpHost.Trim());c.Parameters.AddWithValue("$p",s.SmtpPort);c.Parameters.AddWithValue("$s",s.SmtpSecurity);c.Parameters.AddWithValue("$l",s.SmtpLogin.Trim());c.Parameters.AddWithValue("$k",s.SmtpSecret);c.Parameters.AddWithValue("$g",s.Signature);c.ExecuteNonQuery();
    }
    public List<Contact> Contacts(long? book,bool includeCommon=true,bool all=false)
    {
        using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT id,account_id,name,email,notes FROM contacts"+(all?"":" WHERE account_id IS $a"+(book.HasValue&&includeCommon?" OR account_id IS NULL":""))+" ORDER BY name COLLATE NOCASE,email";c.Parameters.AddWithValue("$a",(object?)book??DBNull.Value);using var r=c.ExecuteReader();var result=new List<Contact>();while(r.Read())result.Add(new(r.GetInt64(0),r.IsDBNull(1)?null:r.GetInt64(1),r.GetString(2),r.GetString(3),r.GetString(4)));return result;
    }
    public long SaveContact(Contact contact)
    {
        if(!MailboxAddress.TryParse(contact.Email,out var email)||email.Address!=contact.Email.Trim()||contact.Email.IndexOfAny(['\r','\n'])>=0)throw new ArgumentException("Укажите один корректный email.");
        using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT id FROM contacts WHERE account_id IS $a AND email=$e COLLATE NOCASE AND id<>$id";c.Parameters.AddWithValue("$a",(object?)contact.AccountId??DBNull.Value);c.Parameters.AddWithValue("$e",contact.Email.Trim());c.Parameters.AddWithValue("$id",contact.Id);if(c.ExecuteScalar()!=null)throw new ArgumentException("Этот адрес уже есть в выбранном справочнике.");c.CommandText=contact.Id==0?"INSERT INTO contacts(account_id,name,email,notes) VALUES($a,$n,$e,$v) RETURNING id":"UPDATE contacts SET account_id=$a,name=$n,email=$e,notes=$v WHERE id=$id RETURNING id";c.Parameters.AddWithValue("$n",contact.Name.Trim());c.Parameters.AddWithValue("$v",contact.Notes);return (long)c.ExecuteScalar()!;
    }
    public void DeleteContact(long id){using var db=Open();using var c=db.CreateCommand();c.CommandText="DELETE FROM contacts WHERE id=$i";c.Parameters.AddWithValue("$i",id);c.ExecuteNonQuery();}
    public int SetMarks(IEnumerable<long> ids,bool? favorite=null,string? tags=null,string? color=null)
    {
        if(color!=null&&!MarkColors.Contains(color))throw new ArgumentException("Выберите цвет из палитры.");
        if(tags!=null)tags=string.Join(", ",tags.Split(',').Select(t=>t.Trim()).Where(t=>t.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Take(20).Select(t=>t[..Math.Min(40,t.Length)]));
        using var db=Open();using var tx=db.BeginTransaction();Choose(db,tx,ids);using var c=db.CreateCommand();c.Transaction=tx;c.CommandText="INSERT OR IGNORE INTO message_marks(message_id) SELECT id FROM messages WHERE id IN(SELECT id FROM chosen_messages);UPDATE message_marks SET favorite=COALESCE($f,favorite),tags=COALESCE($t,tags),color=COALESCE($c,color) WHERE message_id IN(SELECT id FROM chosen_messages)";c.Parameters.AddWithValue("$f",favorite.HasValue?favorite.Value?1:0:DBNull.Value);c.Parameters.AddWithValue("$t",(object?)tags??DBNull.Value);c.Parameters.AddWithValue("$c",(object?)color??DBNull.Value);var changed=c.ExecuteNonQuery();tx.Commit();return changed;
    }
    public List<MailRule> Rules(long account)
    {
        using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT id,kind,needle,folder_id,enabled FROM mail_rules WHERE account_id=$a ORDER BY id";c.Parameters.AddWithValue("$a",account);using var r=c.ExecuteReader();var result=new List<MailRule>();while(r.Read())result.Add(new(r.GetInt64(0),account,r.GetString(1),r.GetString(2),r.GetInt64(3),r.GetBoolean(4)));return result;
    }
    public long SaveRule(MailRule rule)
    {
        if(rule.Kind is not ("sender" or "subject" or "contains")||string.IsNullOrWhiteSpace(rule.Needle)||rule.Needle.Length>500)throw new ArgumentException("Укажите условие правила (до 500 символов).");
        if(!Folders().Any(f=>f.Id==rule.FolderId&&f.AccountId==rule.AccountId&&f.Path!="@local/trash"))throw new ArgumentException("Выберите папку назначения в этом же ящике.");
        if(rule.Kind=="sender"&&(!MailboxAddress.TryParse(rule.Needle,out var m)||m.Address!=rule.Needle.Trim()))throw new ArgumentException("Для отправителя укажите точный email.");
        using var db=Open();using var c=db.CreateCommand();c.CommandText=rule.Id==0?"INSERT INTO mail_rules(account_id,kind,needle,folder_id,enabled) VALUES($a,$k,$n,$f,$e) RETURNING id":"UPDATE mail_rules SET kind=$k,needle=$n,folder_id=$f,enabled=$e WHERE id=$i AND account_id=$a RETURNING id";c.Parameters.AddWithValue("$a",rule.AccountId);c.Parameters.AddWithValue("$i",rule.Id);c.Parameters.AddWithValue("$k",rule.Kind);c.Parameters.AddWithValue("$n",rule.Needle.Trim());c.Parameters.AddWithValue("$f",rule.FolderId);c.Parameters.AddWithValue("$e",rule.Enabled?1:0);var id=(long)c.ExecuteScalar()!;ruleCache.TryRemove(rule.AccountId,out _);return id;
    }
    public void DeleteRule(MailRule rule){using var db=Open();using var c=db.CreateCommand();c.CommandText="DELETE FROM mail_rules WHERE id=$i AND account_id=$a";c.Parameters.AddWithValue("$i",rule.Id);c.Parameters.AddWithValue("$a",rule.AccountId);c.ExecuteNonQuery();ruleCache.TryRemove(rule.AccountId,out _);}
    public int ApplyRules(long account,long[]? ids=null)
    {
        var rules=Rules(account).Where(r=>r.Enabled).ToList();if(rules.Count==0)return 0;var allowed=Folders().Where(f=>f.AccountId==account&&f.Path!="@local/trash").Select(f=>f.Id).ToHashSet();
        var rows=new List<(long Id,string Sender,string Subject,long Folder)>();using(var db=Open()){using var c=db.CreateCommand();c.CommandText="SELECT m.id,m.sender,m.subject,m.folder_id FROM messages m JOIN folders f ON f.id=m.folder_id WHERE m.account_id=$a AND f.is_local=0 AND NOT EXISTS(SELECT 1 FROM message_locations l WHERE l.message_id=m.id)";c.Parameters.AddWithValue("$a",account);using var r=c.ExecuteReader();var selected=ids?.ToHashSet();while(r.Read())if(selected==null||selected.Contains(r.GetInt64(0)))rows.Add((r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetInt64(3)));}
        var groups=new Dictionary<long,List<long>>();foreach(var row in rows)
        {
            var rule=rules.FirstOrDefault(r=>allowed.Contains(r.FolderId)&&(r.Kind switch{"sender"=>InternetAddressList.TryParse(row.Sender,out var a)&&a.Mailboxes.Any(m=>m.Address.Equals(r.Needle,StringComparison.OrdinalIgnoreCase)),"subject"=>row.Subject.Trim().Equals(r.Needle,StringComparison.OrdinalIgnoreCase),_=>row.Subject.Contains(r.Needle,StringComparison.OrdinalIgnoreCase)}));
            if(rule==null||rule.FolderId==row.Folder)continue;if(!groups.TryGetValue(rule.FolderId,out var values))groups[rule.FolderId]=values=new();values.Add(row.Id);
        }
        int changed=0;foreach(var group in groups)changed+=MoveMessages(group.Value,group.Key);return changed;
    }
    void ApplyNewRules(long account,long id){if(ruleCache.GetOrAdd(account,a=>Rules(a).Any(r=>r.Enabled)))ApplyRules(account,[id]);}
    public long SaveDraft(MailDraft d)
    {
        using var db=Open();using var c=db.CreateCommand();c.CommandText=d.Id==0?"INSERT INTO drafts(account_id,recipients,cc,bcc,subject,body,attachments,status,updated,include_signature) VALUES($a,$t,$c,$b,$s,$v,$f,$r,$u,$g) RETURNING id":"UPDATE drafts SET account_id=$a,recipients=$t,cc=$c,bcc=$b,subject=$s,body=$v,attachments=$f,status=$r,updated=$u,include_signature=$g WHERE id=$i AND status NOT IN ('sent','sending','unknown','connecting') RETURNING id";c.Parameters.AddWithValue("$i",d.Id);c.Parameters.AddWithValue("$a",d.AccountId);c.Parameters.AddWithValue("$t",d.To);c.Parameters.AddWithValue("$c",d.Cc);c.Parameters.AddWithValue("$b",d.Bcc);c.Parameters.AddWithValue("$s",d.Subject);c.Parameters.AddWithValue("$v",d.Body);c.Parameters.AddWithValue("$f",JsonSerializer.Serialize(d.Attachments));c.Parameters.AddWithValue("$r",d.Status);c.Parameters.AddWithValue("$u",DateTimeOffset.UtcNow.ToUnixTimeSeconds());c.Parameters.AddWithValue("$g",d.Signature?1:0);return c.ExecuteScalar() is long value?value:throw new InvalidOperationException("Черновик уже отправлен или результат отправки неизвестен. Создайте новую копию после проверки доставки.");
    }
    public List<MailDraft> Drafts(long? account=null)
    {
        using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT id,account_id,recipients,cc,bcc,subject,body,attachments,status,include_signature FROM drafts WHERE status<>'sent'"+(account.HasValue?" AND account_id=$a":"")+" ORDER BY updated DESC";c.Parameters.AddWithValue("$a",(object?)account??DBNull.Value);using var r=c.ExecuteReader();var result=new List<MailDraft>();while(r.Read())result.Add(new(r.GetInt64(0),r.GetInt64(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6),JsonSerializer.Deserialize<string[]>(r.GetString(7))??[],r.GetString(8),r.GetBoolean(9)));return result;
    }
    public void DraftStatus(long id,string status){using var db=Open();using var c=db.CreateCommand();c.CommandText="UPDATE drafts SET status=$s,updated=$u WHERE id=$i";c.Parameters.AddWithValue("$s",status);c.Parameters.AddWithValue("$i",id);c.Parameters.AddWithValue("$u",DateTimeOffset.UtcNow.ToUnixTimeSeconds());c.ExecuteNonQuery();}
    public void ClaimDraft(long id){using var db=Open();using var c=db.CreateCommand();c.CommandText="UPDATE drafts SET status='connecting' WHERE id=$i AND status IN('draft','failed')";c.Parameters.AddWithValue("$i",id);if(c.ExecuteNonQuery()!=1)throw new InvalidOperationException("Это письмо уже обрабатывается или отправлено.");}
    public AnalyticsResult Analytics(long? account,DateTime from,DateTime to,string period)
    {
        var periods=new Dictionary<string,(long Total,long Attach)>();var senders=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);long total=0,unread=0,favorites=0,attachments=0;
        using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT m.date,m.sender,m.has_attachments,COALESCE(s.is_read,0),COALESCE(k.favorite,0) FROM messages m LEFT JOIN message_states s ON s.message_id=m.id LEFT JOIN message_marks k ON k.message_id=m.id WHERE m.date>=$f AND m.date<$t"+(account.HasValue?" AND m.account_id=$a":"");c.Parameters.AddWithValue("$f",new DateTimeOffset(from.Date).ToUnixTimeSeconds());c.Parameters.AddWithValue("$t",new DateTimeOffset(to.Date.AddDays(1)).ToUnixTimeSeconds());c.Parameters.AddWithValue("$a",(object?)account??DBNull.Value);using var r=c.ExecuteReader();while(r.Read())
        {
            var date=DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(0)).LocalDateTime;var key=period switch{"Годы"=>date.ToString("yyyy"),"Кварталы"=>$"{date.Year} · {(date.Month-1)/3+1} кв.",_=>date.ToString("yyyy-MM")};var v=periods.GetValueOrDefault(key);periods[key]=(v.Total+1,v.Attach+(r.GetBoolean(2)?1:0));total++;if(!r.GetBoolean(3))unread++;if(r.GetBoolean(4))favorites++;if(r.GetBoolean(2))attachments++;var name=InternetAddressList.TryParse(r.GetString(1),out var addresses)?addresses.Mailboxes.FirstOrDefault()?.Address??r.GetString(1):r.GetString(1);senders[name]=senders.GetValueOrDefault(name)+1;
        }
        for(var d=new DateTime(from.Year,from.Month,1);d<=to;d=d.AddMonths(1)){var key=period switch{"Годы"=>d.ToString("yyyy"),"Кварталы"=>$"{d.Year} · {(d.Month-1)/3+1} кв.",_=>d.ToString("yyyy-MM")};periods.TryAdd(key,(0,0));}
        return new(total,unread,favorites,attachments,periods.OrderBy(x=>x.Key).Select(x=>new PeriodCount(x.Key,x.Value.Total,x.Value.Attach)).ToList(),senders.OrderByDescending(x=>x.Value).Take(12).ToList());
    }
}
