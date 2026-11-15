using System.Reflection;
using MimeKit;
using System.Text;

namespace MailArchive;

internal static class UiFunctionalTests
{
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static T Field<T>(object value,string name)=>(T)value.GetType().GetField(name,Private)!.GetValue(value)!;
    static void Set(object value,string name,object? data)=>value.GetType().GetField(name,Private)!.SetValue(value,data);
    static IEnumerable<Control> All(Control root){foreach(Control child in root.Controls){yield return child;foreach(var nested in All(child))yield return nested;}}
    static RoundedButton Button(Control root,string text)=>All(root).OfType<RoundedButton>().First(b=>b.Text==text);
    // Invoke the same OnClick route used by a mouse, rather than IButtonControl.PerformClick.
    static void Click(RoundedButton button)=>typeof(RoundedButton).GetMethod("OnClick",Private)!.Invoke(button,[EventArgs.Empty]);
    static void Escape(Form form)=>typeof(Form).GetMethod("ProcessDialogKey",Private)!.Invoke(form,[Keys.Escape]);
    static async Task Search(MainForm form){await Task.Delay(400);await (Task)typeof(MainForm).GetMethod("Search",Private)!.Invoke(form,null)!;}
    static void NextDialog<T>(Action<T> action,Action trigger) where T:Form
    {
        Exception? error=null;bool handled=false;using var timer=new System.Windows.Forms.Timer{Interval=40};
        timer.Tick+=(_,_)=>{var dialog=Application.OpenForms.OfType<T>().LastOrDefault();if(dialog==null)return;timer.Stop();handled=true;try{action(dialog);}catch(Exception ex){error=ex;dialog.Close();}};timer.Start();trigger();timer.Stop();
        if(error!=null)throw error;if(!handled)throw new Exception("Expected dialog did not open: "+typeof(T).Name);
    }
    public static async Task Run(string destination,Form owner)
    {
        var report=new List<string>();var reportPath=Path.Combine(destination,"functional-results.txt");
        void Check(bool condition,string message){if(!condition)throw new Exception("FAIL: "+message);report.Add("PASS: "+message);File.WriteAllLines(reportPath,report);}
        void Modal(AccountDialog dialog,Action<AccountDialog> action,DialogResult expected)
        {
            using(dialog){dialog.Opacity=0;dialog.ShowInTaskbar=false;NextDialog(action,()=>Check(dialog.ShowDialog(owner)==expected,"Результат модального окна: "+expected));}
        }
        try
        {
            Modal(new(),d=>Click(Button(d,"Отмена")),DialogResult.Cancel);
            Check(true,"Отмена настроек по маршруту клика мышью");
            Modal(new(),d=>Escape(d),DialogResult.Cancel);Check(true,"Esc закрывает настройки");
            Modal(new(),d=>
            {
                Click(Button(d,"Сохранить"));Check(d.DialogResult==DialogResult.None&&d.Result==null,"Пустое название не сохраняется");
                Field<FieldBox>(d,"name").Text="Тестовая почта";Click(Button(d,"Сохранить"));Check(d.Result==null,"Проверка обязательных сервера и логина");
                var protocol=Field<ComboBox>(d,"protocol");protocol.SelectedItem="POP3";Check(Field<NumericUpDown>(d,"port").Value==995,"Порт POP3 по умолчанию");protocol.SelectedItem="IMAP";Check(Field<NumericUpDown>(d,"port").Value==993,"Порт IMAP по умолчанию");
                Field<FieldBox>(d,"host").Text="imap.example.test";Field<FieldBox>(d,"login").Text="user@example.test";Field<FieldBox>(d,"password").Text="test-secret";Field<NumericUpDown>(d,"port").Value=143;Field<ComboBox>(d,"security").SelectedItem="STARTTLS";
                Click(Button(d,"Сохранить"));Check(d.Result is {Name:"Тестовая почта",Host:"imap.example.test",Login:"user@example.test",Port:143,Security:"STARTTLS"}&&d.Result.Password=="test-secret","Все поля удалённого ящика сохраняются корректно");
            },DialogResult.OK);
            Modal(new(),d=>{Field<ComboBox>(d,"protocol").SelectedItem="Локальный";Check(!Field<FieldBox>(d,"host").Enabled&&!Field<FieldBox>(d,"password").Enabled,"Локальный ящик отключает сетевые поля");Field<FieldBox>(d,"name").Text="Локальный тест";Click(Button(d,"Сохранить"));Check(d.Result?.Protocol=="Локальный","Сохранение локального ящика");},DialogResult.OK);
            var original=new Account(12,"Исходный","IMAP","imap.example.test",993,"SSL/TLS","user@example.test",Account.Protect("saved-secret"));
            Modal(new(original),d=>{Field<FieldBox>(d,"name").Text="Переименованный";Click(Button(d,"Сохранить"));Check(d.Result?.Name=="Переименованный"&&d.Result.Password=="saved-secret","Настройки сохраняют прежний пароль при пустом поле");},DialogResult.OK);
            using var store=new ArchiveStore(Path.Combine(destination,"functional-archive"));var a=store.SaveAccount(new(0,"Первый","Локальный","",993,"SSL/TLS","",""));var b=store.SaveAccount(new(0,"Второй","Локальный","",993,"SSL/TLS","",""));var folder=store.FolderId(a,"Входящие");
            using(var msg=new MimeMessage()){msg.From.Add(new MailboxAddress("Алёна","alena@example.test"));msg.To.Add(new MailboxAddress("Я","me@example.test"));msg.Subject="Договор ноября";msg.Date=new(2026,11,5,12,0,0,TimeSpan.Zero);var builder=new BodyBuilder{TextBody="Уникальный текст для поиска."};builder.Attachments.Add("test.txt",Encoding.UTF8.GetBytes("attachment bytes"));msg.Body=builder.ToMessageBody();store.AddMessage(a,folder,"main-fixture",msg,default);}
            for(int i=0;i<150;i++){using var msg=new MimeMessage();msg.From.Add(new MailboxAddress("Другой","other@example.test"));msg.Subject="Архив "+i;msg.Date=DateTimeOffset.UnixEpoch.AddMinutes(i);msg.Body=new TextPart("plain"){Text="Тест страницы"};store.AddMessage(a,folder,"page:"+i,msg,default);}
            var raw=Path.Combine(destination,"source.msg");File.WriteAllText(raw,"original-msg-fixture");store.SaveOriginalMsg(folder,"main-fixture",raw);
            foreach(var mode in new[]{"files","folder","pst","cancel","escape"})
            {
                using var dialog=new ImportDialog(store.Accounts(),a){Opacity=0,ShowInTaskbar=false};
                NextDialog<ImportDialog>(d=>{Field<ComboBox>(d,"account").SelectedItem=store.Accounts().First(x=>x.Id==b);if(mode=="escape")Escape(d);else Click(Button(d,mode switch{"files"=>"Выбрать EML / MBOX / MSG","folder"=>"Выбрать папку Thunderbird / EML","pst"=>"Импортировать Outlook PST",_=>"Отмена"}));},()=>Check(dialog.ShowDialog(owner)==(mode is "cancel" or "escape"?DialogResult.Cancel:DialogResult.OK),"Окно импорта: "+mode));
                if(mode is not ("cancel" or "escape"))Check(dialog.Mode==mode&&dialog.SelectedAccount.Id==b,"Способ импорта и привязка к ящику: "+mode);
            }
            var fake=new TestDialogs();using var main=new MainForm(store,fake){Opacity=0,ShowInTaskbar=false};main.Show(owner);await Search(main);
            await Task.Run(()=>MailboxFiles.RefreshAll(store));Check(File.Exists(MailboxFiles.FilePath(store,a))&&File.Exists(MailboxFiles.FilePath(store,b))&&MailboxFiles.FilePath(store,a)!=MailboxFiles.FilePath(store,b),"Отдельный файл данных для каждого ящика");
            using(var shard=MailboxFiles.TryOpenForSearch(store,a)){Check(shard!=null,"Поиск выбранного ящика использует его файл");using var command=shard!.CreateCommand();command.CommandText="SELECT COUNT(*) FROM messages";Check((long)command.ExecuteScalar()! ==151,"Файл ящика содержит все его письма");command.CommandText="SELECT content FROM originals WHERE path=(SELECT raw_path FROM messages ORDER BY date DESC LIMIT 1)";var bytes=(byte[])command.ExecuteScalar()!;using var originalMessage=MimeMessage.Load(new MemoryStream(bytes));Check(originalMessage.Subject=="Договор ноября"&&originalMessage.Attachments.Count()==1,"В файле ящика есть MIME-оригинал с вложением");command.CommandText="SELECT secret FROM accounts LIMIT 1";Check((string)command.ExecuteScalar()! =="","Файл ящика не дублирует пароль");}
            Check(!Field<CheckBox>(main,"deleteAfterSync").Checked,"Очистка сервера по умолчанию выключена");
            Check(Field<long>(main,"count")==151,"Список загружает письма из архива");Click(Field<RoundedButton>(main,"next"));await Search(main);Check(Field<int>(main,"page")==1,"Следующая страница");Click(Field<RoundedButton>(main,"previous"));await Search(main);Check(Field<int>(main,"page")==0,"Предыдущая страница");
            var search=Field<FieldBox>(main,"search");var sender=Field<FieldBox>(main,"sender");var subject=Field<FieldBox>(main,"subject");var from=Field<DateField>(main,"from");var to=Field<DateField>(main,"to");
            search.Text="уникальн";sender.Text="АЛЁНА";subject.Text="ноября";Click(Field<AttachmentFilter>(main,"attachments"));from.Value=new(2026,11,5);to.Value=from.Value;from.Checked=to.Checked=true;await Search(main);Check(Field<long>(main,"count")==1,"Все поля поиска, вложения и даты вместе");
            from.Value=new(2026,11,6);to.Value=from.Value;await Search(main);Check(Field<long>(main,"count")==0,"Изменение даты обновляет результат");Click(Button(main,"Сбросить"));await Search(main);Check(search.Text==""&&sender.Text==""&&subject.Text==""&&!from.Checked&&!to.Checked&&Field<long>(main,"count")==151,"Сброс очищает все фильтры");
            var addressFolder=store.FolderId(b,"Проверка адреса");using(var mail=new MimeMessage()){mail.From.Add(new MailboxAddress("Алёна","prefixalena@example.test"));mail.Subject="Другой адрес";mail.Date=DateTimeOffset.UtcNow;mail.Body=new TextPart("plain"){Text="other"};store.AddMessage(b,addressFolder,"address-test",mail,default);}
            typeof(MainForm).GetMethod("FindSenderAddress",Private)!.Invoke(main,["alena@example.test"]);await Search(main);Check(Field<long>(main,"count")==1&&sender.Text=="alena@example.test"&&Field<string?>(main,"exactSenderAddress")==sender.Text,"Контекстный поиск фильтрует по точному email, исключая похожие адреса");
            var menu=Field<ContextMenuStrip>(main,"mailMenu");((ToolStripMenuItem)menu.Items[0]).PerformClick();await Search(main);Check(Field<long>(main,"count")==1&&subject.Text==""&&!from.Checked&&!to.Checked,"Меню письма ищет все письма от адреса без фильтра темы");store.DeleteLocal(null,store.Folders().Single(f=>f.Id==addressFolder));Click(Button(main,"Сбросить"));await Search(main);
            var currentTree=Field<ArchiveTreeView>(main,"tree");currentTree.SelectedNode=AllNodes(currentTree.Nodes).First(n=>n.Tag is Folder f&&f.Id==folder);typeof(MainForm).GetMethod("FindSenderAddress",Private)!.Invoke(main,["alena@example.test"]);await Search(main);Check(Field<long?>(main,"selectedFolder")==folder&&Field<long?>(main,"selectedAccount")==a&&Field<long>(main,"count")==1,"Поиск по адресу сохраняет текущую папку и ящик");currentTree.SelectedNode=currentTree.Nodes[0];Click(Button(main,"Сбросить"));await Search(main);
            var detail=Field<MailDetail>(main,"current");fake.SavePath=Path.Combine(destination,"export.eml");Click(Button(main,"Сохранить EML"));Check(File.ReadAllBytes(fake.SavePath).SequenceEqual(File.ReadAllBytes(detail.RawPath)),"Кнопка экспорта EML сохраняет оригинальные байты");fake.SavePath=null;Click(Button(main,"Сохранить EML"));Check(true,"Отмена выбора файла экспорта");
            Click(Button(main,"Копировать"));Check(fake.Copied==detail.Body,"Команда копирования получает полный текст");fake.SavePath=Path.Combine(destination,"attachment.txt");Click(Field<FlowLayoutPanel>(main,"attachmentPanel").Controls.OfType<RoundedButton>().First());Check(File.ReadAllText(fake.SavePath)=="attachment bytes","Кнопка вложения сохраняет содержимое");
            fake.SavePath=Path.Combine(destination,"export.msg");Click(Field<RoundedButton>(main,"originalButton"));Check(File.ReadAllBytes(raw).SequenceEqual(File.ReadAllBytes(fake.SavePath)),"Кнопка исходного MSG сохраняет байты");
            main.PreviewLayout(660,600,false);Click(Field<RoundedButton>(main,"foldersButton"));Check(!Field<SplitContainer>(main,"outer").Panel1Collapsed,"Кнопка папок открывает панель");Click(Field<RoundedButton>(main,"foldersButton"));Check(Field<SplitContainer>(main,"outer").Panel1Collapsed,"Кнопка папок скрывает панель");main.PreviewLayout(660,600,true,true);Click(Field<RoundedButton>(main,"backButton"));Check(!Field<SplitContainer>(main,"reader").Panel1Collapsed,"Возврат из письма к списку");main.PreviewLayout(1400,850,false);
            NextDialog<AccountDialog>(d=>Click(Button(d,"Отмена")),()=>Click(Field<RoundedButton>(main,"addButton")));Check(store.Accounts().Count==2,"Отмена добавления ящика не меняет базу");
            NextDialog<AccountDialog>(d=>{Field<FieldBox>(d,"name").Text="Новый тест";Field<ComboBox>(d,"protocol").SelectedItem="Локальный";Click(Button(d,"Сохранить"));},()=>Click(Field<RoundedButton>(main,"addButton")));Check(store.Accounts().Count==3,"Добавление ящика из главного окна");
            NextDialog<AccountDialog>(d=>{Field<FieldBox>(d,"name").Text="Изменённый тест";Click(Button(d,"Сохранить"));},()=>Click(Field<RoundedButton>(main,"editButton")));Check(store.Accounts().Any(x=>x.Name=="Изменённый тест"),"Кнопка настроек сохраняет изменение");
            NextDialog<ImportDialog>(d=>Click(Button(d,"Отмена")),()=>Click(Field<RoundedButton>(main,"importButton")));Check(true,"Отмена импорта из главного окна");
            foreach(var caption in new[]{"Выбрать EML / MBOX / MSG","Выбрать папку Thunderbird / EML","Импортировать Outlook PST"}){NextDialog<ImportDialog>(d=>Click(Button(d,caption)),()=>Click(Field<RoundedButton>(main,"importButton")));await Task.Delay(50);}Check(fake.FileRequests==2&&fake.FolderRequests==1,"Все варианты импорта вызывают нужный выбор файла/папки; отмена безопасна");
            Click(Field<RoundedButton>(main,"syncButton"));await Task.Delay(200);Check(fake.Messages.Any(x=>x.Contains("локальный",StringComparison.OrdinalIgnoreCase)),"Синхронизация локального ящика сообщает об импорте");
            var started=new TaskCompletionSource();Func<IProgress<JobProgress>,CancellationToken,Task<JobResult>> run=async(_,ct)=>{started.SetResult();await Task.Delay(Timeout.Infinite,ct);return new(0,0,0);};var job=(Task)typeof(MainForm).GetMethod("Job",Private)!.Invoke(main,[run])!;await started.Task;Check(!Field<RoundedButton>(main,"syncButton").Enabled,"Сетевые команды блокируются на время операции");Click(Field<RoundedButton>(main,"cancelButton"));await job;Check(Field<RoundedButton>(main,"syncButton").Enabled&&Field<Label>(main,"status").Text.StartsWith("Остановлено"),"Отмена фоновой операции и восстановление кнопок");
            var tree=Field<ArchiveTreeView>(main,"tree");tree.SelectedNode=tree.Nodes.Cast<TreeNode>().First(n=>n.Tag is Account x&&x.Id==a);fake.NewName="Переименованный ящик";await (Task)typeof(MainForm).GetMethod("RenameSelected",Private)!.Invoke(main,null)!;Check(store.Accounts().Single(x=>x.Id==a).Name==fake.NewName,"Переименование ящика через управление");
            var nested=store.FolderId(a,"Родитель/Дочерняя");Check(store.Folders().Any(f=>f.Path=="Родитель"&&f.AccountId==a),"Вложенная папка имеет управляемого родителя");
            typeof(MainForm).GetMethod("ReloadTree",Private)!.Invoke(main,null);var folderNode=AllNodes(tree.Nodes).First(n=>n.Tag is Folder f&&f.Id==folder);tree.SelectedNode=folderNode;fake.NewName="Мои входящие";await (Task)typeof(MainForm).GetMethod("RenameSelected",Private)!.Invoke(main,null)!;Check(store.Folders().Single(f=>f.Id==folder).DisplayName==fake.NewName&&store.FolderId(a,"Входящие")==folder,"Переименование папки сохраняет идентичность синхронизации");
            fake.DeleteApproved=false;await (Task)typeof(MainForm).GetMethod("DeleteSelected",Private)!.Invoke(main,null)!;Check(store.SourceKeys(folder).Count==151,"Отмена удаления папки сохраняет письма");
            using(var msg=new MimeMessage()){msg.From.Add(new MailboxAddress("Test","test@example.test"));msg.Subject="Дочерняя папка";msg.Date=DateTimeOffset.UtcNow;msg.Body=new TextPart("plain"){Text="subtree-delete-marker"};store.AddMessage(a,nested,"nested",msg,default);store.AddMessage(b,store.FolderId(b,"Shared"),"shared",msg,default);}
            var shared=store.Search(new(b,null,"subtree-delete-marker","","",false,null,null),0).Rows.Single();var sharedPath=store.Detail(shared.Id).RawPath;
            typeof(MainForm).GetMethod("ReloadTree",Private)!.Invoke(main,null);tree.SelectedNode=AllNodes(tree.Nodes).First(n=>n.Tag is Folder f&&f.Path=="Родитель");fake.DeleteApproved=true;await (Task)typeof(MainForm).GetMethod("DeleteSelected",Private)!.Invoke(main,null)!;Check(!store.Folders().Any(f=>f.AccountId==a&&f.Path.StartsWith("Родитель"))&&File.Exists(sharedPath),"Удаление поддерева сохраняет общий оригинал другого ящика");
            tree.SelectedNode=tree.Nodes.Cast<TreeNode>().First(n=>n.Tag is Account x&&x.Id==a);await (Task)typeof(MainForm).GetMethod("DeleteSelected",Private)!.Invoke(main,null)!;Check(!store.Accounts().Any(x=>x.Id==a)&&store.Search(new(b,null,"subtree-delete-marker","","",false,null,null),0).Count==1,"Удаление ящика не затрагивает другие ящики и поиск");
            using(var db=store.Open()){using var command=db.CreateCommand();command.CommandText="PRAGMA integrity_check";Check((string)command.ExecuteScalar()! =="ok","Целостность базы после удаления");command.CommandText="INSERT INTO mail_fts(mail_fts,rank) VALUES('integrity-check',1)";command.ExecuteNonQuery();Check(true,"Целостность FTS после удаления писем");}
            Check(!File.Exists(MailboxFiles.FilePath(store,a))&&File.Exists(MailboxFiles.FilePath(store,b)),"Удаление ящика удаляет только его файл данных");
            var remote=store.SaveAccount(new(0,"Remote test","IMAP","localhost",993,"SSL/TLS","test",Account.Protect("test")));typeof(MainForm).GetMethod("ReloadTree",Private)!.Invoke(main,null);tree.SelectedNode=tree.Nodes.Cast<TreeNode>().Single(n=>n.Tag is Account x&&x.Id==remote);Field<CheckBox>(main,"deleteAfterSync").Checked=true;Click(Field<RoundedButton>(main,"syncButton"));await Task.Delay(50);Check(fake.CleanupRequests==1&&Field<CancellationTokenSource?>(main,"operation")==null,"Отказ в подтверждении очистки не запускает сетевую операцию");Field<CheckBox>(main,"deleteAfterSync").Checked=false;
            tree.SelectedNode=tree.Nodes[0];Click(Field<RoundedButton>(main,"allCleanupButton"));await Task.Delay(50);Check(fake.AllCleanupRequests==1&&Field<CancellationTokenSource?>(main,"operation")==null,"Общая очистка запрашивает одно подтверждение независимо от выбранного ящика; отказ не запускает сеть");
            var source=new TaskCompletionSource();Func<IProgress<JobProgress>,CancellationToken,Task<JobResult>> hold=async(_,ct)=>{source.SetResult();await Task.Delay(Timeout.Infinite,ct);return new(0,0,0);};var held=(Task)typeof(MainForm).GetMethod("Job",Private)!.Invoke(main,[hold])!;await source.Task;Check(!Field<RoundedButton>(main,"allCleanupButton").Enabled,"Общая очистка блокируется во время другой операции");Click(Field<RoundedButton>(main,"cancelButton"));await held;Check(Field<RoundedButton>(main,"allCleanupButton").Enabled,"Общая очистка снова доступна после отмены");
            main.Close();report.Add("ALL FUNCTIONAL UI TESTS PASSED");File.WriteAllLines(reportPath,report);
        }
        catch(Exception ex){report.Add(ex.ToString());File.WriteAllLines(reportPath,report);throw;}
    }
    sealed class TestDialogs:ArchiveDialogs
    {
        public string? SavePath,Copied,NewName;public bool DeleteApproved;public int FileRequests,FolderRequests,CleanupRequests,AllCleanupRequests;public List<string> Messages=[];
        public override string? Save(IWin32Window owner,string type,string name)=>SavePath;
        public override string[]? ImportFiles(IWin32Window owner,bool pst){FileRequests++;return null;}
        public override string? ImportFolder(IWin32Window owner){FolderRequests++;return null;}
        public override void CopyText(string text)=>Copied=text;
        public override void Message(IWin32Window owner,string message)=>Messages.Add(message);
        public override string? Rename(IWin32Window owner,string caption,string name)=>NewName;
        public override bool ConfirmDelete(IWin32Window owner,string message)=>DeleteApproved;
        public override bool ConfirmServerCleanup(IWin32Window owner,string account){CleanupRequests++;return false;}
        public override bool ConfirmAllServerCleanup(IWin32Window owner,string[] accounts,string[] excluded){AllCleanupRequests++;return false;}
    }
    static IEnumerable<TreeNode> AllNodes(TreeNodeCollection nodes){foreach(TreeNode node in nodes){yield return node;foreach(var child in AllNodes(node.Nodes))yield return child;}}
}
