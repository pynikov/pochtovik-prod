using System.Security.Cryptography;
using System.Text;

namespace MailArchive;

public sealed partial class ArchiveStore
{
    public bool WindowsPasswordProtection
    {
        get{using var db=Open();using var c=db.CreateCommand();c.CommandText="SELECT value FROM client_preferences WHERE key='windows_passwords'";return c.ExecuteScalar() as string=="1";}
    }
    public string ProtectCredential(string value)=>WindowsPasswordProtection?Account.ProtectWindows(value):Account.Protect(value);
    public void ProtectSavedCredentials()
    {
        var accounts=Accounts();var values=accounts.Select(a=>(a.Id,Secret:Account.ProtectWindows(a.Password))).ToList();var senders=accounts.Select(a=>Sender(a.Id)).Where(s=>s.SmtpSecret.Length>0).Select(s=>(s.AccountId,Secret:Account.ProtectWindows(new Account(0,"","","",1,"","",s.SmtpSecret).Password))).ToList();
        using var db=Open();using var tx=db.BeginTransaction();foreach(var item in values){using var c=db.CreateCommand();c.Transaction=tx;c.CommandText="UPDATE accounts SET secret=$s WHERE id=$i";c.Parameters.AddWithValue("$s",item.Secret);c.Parameters.AddWithValue("$i",item.Id);c.ExecuteNonQuery();}foreach(var item in senders){using var c=db.CreateCommand();c.Transaction=tx;c.CommandText="UPDATE sender_settings SET smtp_secret=$s WHERE account_id=$i";c.Parameters.AddWithValue("$s",item.Secret);c.Parameters.AddWithValue("$i",item.AccountId);c.ExecuteNonQuery();}using var policy=db.CreateCommand();policy.Transaction=tx;policy.CommandText="INSERT OR REPLACE INTO client_preferences VALUES('windows_passwords','1')";policy.ExecuteNonQuery();tx.Commit();
    }
    public string OriginalPath(string relative)
    {
        var path=Path.GetFullPath(Path.Combine(Root,relative));var allowed=Path.GetFullPath(Path.Combine(Root,"objects"))+Path.DirectorySeparatorChar;
        if(!path.StartsWith(allowed,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Путь оригинала выходит за пределы objects архива.");return path;
    }
}

public sealed class SecurityForm:ClientDialog
{
    public SecurityForm(ArchiveStore store):base("Безопасность клиента",740,590)
    {
        Row("Просмотр писем",new Label{Text="HTML очищается по списку разрешённых элементов. JavaScript, формы, фреймы, плагины, загрузки и переходы отключены. Внешние картинки и шрифты не загружаются.",ForeColor=Palette.Ink},95);
        Row("Соединения",new Label{Text="IMAP и SMTP используют обязательное TLS-шифрование и проверку сертификата сервера. Отправка не повторяется автоматически после обрыва связи.",ForeColor=Palette.Ink},75);
        var mode=new Label{Text=store.WindowsPasswordProtection?"Пароли защищены Windows DPAPI. На другом ПК их потребуется ввести заново.":"Переносимый режим: пароли в архиве закодированы, но не зашифрованы. Человек с доступом к файлу базы может их прочитать.",ForeColor=store.WindowsPasswordProtection?Color.ForestGreen:Color.DarkOrange};Row("Хранение паролей",mode,90);
        Row("Перенос и копии",new Label{Text="Архив содержит личную переписку и контакты. Резервные копии, сделанные до включения защиты, сохраняют прежний формат паролей. Программа не стирает старые копии автоматически.",ForeColor=Palette.Muted},85);
        Cancel();var protect=Action("Защитить Windows",()=>{if(MessageBox.Show(this,"Защитить сохранённые пароли для текущего пользователя Windows? После переноса на другой компьютер потребуется ввести их заново.",AppBrand.Title("Защита паролей"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;store.ProtectSavedCredentials();mode.ForeColor=Color.ForestGreen;mode.Text="Пароли защищены Windows DPAPI. Новые пароли будут сохраняться с этой защитой.";});protect.Width=190;protect.Enabled=!store.WindowsPasswordProtection;
    }
}
