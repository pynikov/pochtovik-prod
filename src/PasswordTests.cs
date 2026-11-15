using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace MailArchive;

internal static class PasswordTests
{
    public static void Run(string destination)
    {
        Directory.CreateDirectory(destination);var report=new List<string>();
        void Check(bool ok,string text){if(!ok)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines(Path.Combine(destination,"password-tests.txt"),report);}
        foreach(var value in new[]{"","test-secret","пароль 🔑\r\n:+/=",new string('x',10000)})
        {
            var account=new Account(0,"","","",1,"","",Account.Protect(value));
            Check(account.Password==value,"Portable password round-trip, length "+value.Length);
        }
        Check(new Account(0,"","","",1,"","","portable:v1:dGVzdA==").Password=="test","Known portable format decodes without Windows keys");
        var root=Path.Combine(destination,"original");long id;
        using(var store=new ArchiveStore(root))
        {
            var legacy=Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes("legacy-test-only"),null,DataProtectionScope.CurrentUser));
            id=store.SaveAccount(new(0,"Legacy","IMAP","localhost",993,"SSL/TLS","fixture",legacy));
            Check(store.MigratePortablePasswords()==1,"Legacy DPAPI password migrates automatically");
            var account=store.Accounts().Single();Check(account.Secret.StartsWith(Account.PortablePrefix)&&account.Password=="legacy-test-only","Migrated password remains identical");
            Check(store.MigratePortablePasswords()==0,"Migration is idempotent");
            using var input=store.Open();using var output=new SqliteConnection("Data Source="+Path.Combine(destination,"copy.sqlite"));output.Open();input.BackupDatabase(output);
        }
        var moved=Path.Combine(destination,"moved");Directory.CreateDirectory(moved);File.Copy(Path.Combine(destination,"copy.sqlite"),Path.Combine(moved,"archive.sqlite"));
        using(var store=new ArchiveStore(moved))
        {
            var account=store.Accounts().Single();Check(account.Password=="legacy-test-only","Copied database works without any separate key file");
            using(var db=store.Open()){using var cmd=db.CreateCommand();cmd.CommandText="UPDATE accounts SET secret=$s";cmd.Parameters.AddWithValue("$s",Convert.ToBase64String(new byte[64]));cmd.ExecuteNonQuery();}
        }
        using(var store=new ArchiveStore(moved))
        {
            Check(store.Accounts().Count==1,"Unreadable old Windows secret does not block archive opening");
            var account=store.Accounts().Single();store.SaveAccount(account with{Secret=Account.Protect("replacement")});Check(store.Accounts().Single().Password=="replacement","Old unreadable password can be replaced in account settings");
        }
        report.Add("ALL PASSWORD TESTS PASSED");File.WriteAllLines(Path.Combine(destination,"password-tests.txt"),report);
    }
}
