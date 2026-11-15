using System.Security.Cryptography;
using System.Text;

namespace MailArchive;

public sealed record Account(long Id, string Name, string Protocol, string Host, int Port, string Security, string Login, string Secret)
{
    internal const string PortablePrefix="portable:v1:";
    // The portable format is encoding, not encryption. No machine/user key is required.
    public string Password
    {
        get
        {
            if(string.IsNullOrEmpty(Secret))return "";
            if(Secret.StartsWith(PortablePrefix,StringComparison.Ordinal))return Encoding.UTF8.GetString(Convert.FromBase64String(Secret[PortablePrefix.Length..]));
            try{return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Secret.StartsWith("dpapi:v1:",StringComparison.Ordinal)?Secret[9..]:Secret),null,DataProtectionScope.CurrentUser));}
            catch(CryptographicException){throw new InvalidOperationException("Этот старый пароль привязан к прежнему пользователю Windows. Откройте архив на прежнем компьютере новой версией для переноса либо введите пароль заново в настройках ящика.");}
        }
    }
    public static string ProtectWindows(string value)=>string.IsNullOrEmpty(value)?"":"dpapi:v1:"+Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser));
    public static string Protect(string value) => string.IsNullOrEmpty(value)?"":PortablePrefix+Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
    public override string ToString() => Name;
}
public sealed record Folder(long Id, long AccountId, string Path, string Separator, long Count, string DisplayName="",bool IsLocal=false,long Unread=0);
public sealed record MailRow(long Id, string Sender, string Subject, long Date, bool HasAttachments, string Account, string Folder,bool IsRead=false,bool Favorite=false,string Tags="",string Color="");
public sealed record MailDetail(long Id, string Sender, string Recipients, string Subject, long Date, string Body, string RawPath, string Attachments, string Account, string Folder);
public sealed record AttachmentInfo(int Index, string Name, long Size);
public sealed record SearchFilter(long? AccountId, long? FolderId, string Query, string Sender, string Subject, bool Attachments, DateTime? From, DateTime? To,bool ExactSender=false,bool FavoritesOnly=false,string Tag="",string Color="",bool InboxOnly=false);
public sealed record SearchResult(List<MailRow> Rows, long Count);
public sealed record JobProgress(string Text, int Done = 0, int Total = 0);
public sealed record JobResult(int Added, int Skipped, int Errors);
