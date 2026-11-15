using MimeKit;

namespace MailArchive;

public sealed record BookChoice(long? Id,string Label){public override string ToString()=>Label;}
public sealed record FolderChoice(long Id,string Label){public override string ToString()=>Label;}

public class ClientDialog:AppForm
{
    protected readonly TableLayoutPanel Fields=new(){Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Padding=new(18)};
    protected readonly FlowLayoutPanel Actions=new(){Dock=DockStyle.Bottom,AutoSize=true,FlowDirection=FlowDirection.RightToLeft,Padding=new(12),BackColor=Color.White};
    protected readonly Label Error=new(){Dock=DockStyle.Bottom,Height=42,Padding=new(18,8,18,0),ForeColor=Color.Firebrick};
    public ClientDialog(string title,int width=640,int height=620)
    {
        Text=title;Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;ForeColor=Palette.Ink;AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new(width,height);MinimumSize=new(520,420);StartPosition=FormStartPosition.CenterParent;
        Fields.ColumnStyles.Add(new(SizeType.Absolute,145));Fields.ColumnStyles.Add(new(SizeType.Percent,100));Fields.MaximumSize=new(width,0);Resize+=(_,_)=>Fields.MaximumSize=new(ClientSize.Width,0);var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};scroll.Controls.Add(Fields);Controls.Add(scroll);Controls.Add(Error);Controls.Add(Actions);
    }
    protected void Row(string label,Control control,int height=38)
    {
        var row=Fields.RowCount++;Fields.RowStyles.Add(new(SizeType.AutoSize));Fields.Controls.Add(new Label{Text=label,AutoSize=true,MaximumSize=new(135,0),Margin=new(0,10,10,10),ForeColor=Palette.Muted},0,row);control.Dock=DockStyle.Top;control.Height=height;control.Margin=new(0,4,0,9);Fields.Controls.Add(control,1,row);
    }
    protected RoundedButton Action(string text,Action click,bool primary=false){var button=new RoundedButton{Text=text,Primary=primary,Width=145};button.Click+=(_,_)=>{try{Error.Text="";click();}catch(Exception ex){Error.Text=ex.Message;}};Actions.Controls.Add(button);return button;}
    protected void Cancel(){var b=Action("Закрыть",()=>DialogResult=DialogResult.Cancel);CancelButton=b;}
    protected static TextBox Box(string value="",bool multi=false)=>new(){Text=multi?value.ReplaceLineEndings(Environment.NewLine):value,Multiline=multi,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None,BorderStyle=BorderStyle.FixedSingle,AcceptsReturn=multi};
}

public sealed class SenderDialog:ClientDialog
{
    public SenderDialog(ArchiveStore store,Account account):base("Отправка и подпись — "+account.Name,700,760)
    {
        var original=store.Sender(account.Id);var display=Box(original.DisplayName);var from=Box(original.FromAddress);var host=Box(original.SmtpHost);var port=new NumericUpDown{Minimum=1,Maximum=65535,Value=original.SmtpPort};var security=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};security.Items.AddRange(["STARTTLS","SSL/TLS"]);security.SelectedItem=original.SmtpSecurity;var login=Box(original.SmtpLogin);var password=Box();password.UseSystemPasswordChar=true;password.PlaceholderText="Пусто — сохранить прежний; без отдельного пароля используется пароль ящика";var signature=Box(original.Signature,true);var useMailbox=new CheckBox{Text="Использовать пароль получения почты",AutoSize=true,Checked=original.SmtpSecret.Length==0};password.Enabled=!useMailbox.Checked;useMailbox.CheckedChanged+=(_,_)=>password.Enabled=!useMailbox.Checked;
        Row("Имя отправителя",display);Row("Email «От кого»",from);Row("SMTP-сервер",host);Row("Порт",port);Row("Шифрование",security);Row("SMTP-логин",login);Row("Пароль SMTP",password);Row("",useMailbox);Row("Подпись",signature,150);
        Row("",new Label{Text="Подпись добавляется при отправке и автоматически меняется при выборе другого ящика. SMTP не работает без TLS.",ForeColor=Palette.Muted},60);
        SenderSettings Value()=>new(account.Id,display.Text,from.Text,host.Text,(int)port.Value,security.Text,login.Text,useMailbox.Checked?"":password.Text.Length>0?store.ProtectCredential(password.Text):original.SmtpSecret,signature.Text);
        Cancel();Action("Сохранить",()=>{store.SaveSender(Value());DialogResult=DialogResult.OK;},true);
        var test=Action("Проверить SMTP",()=>{});test.Click+=async(_,_)=>{test.Enabled=false;try{var value=Value();using var c=new MailKit.Net.Smtp.SmtpClient{Timeout=15000};using var stop=new CancellationTokenSource(TimeSpan.FromSeconds(25));await c.ConnectAsync(value.SmtpHost,value.SmtpPort,value.SmtpSecurity=="SSL/TLS"?MailKit.Security.SecureSocketOptions.SslOnConnect:MailKit.Security.SecureSocketOptions.StartTls,stop.Token);await c.AuthenticateAsync(value.SmtpLogin,value.SmtpSecret.Length>0?new Account(0,"","","",1,"","",value.SmtpSecret).Password:account.Password,stop.Token);await c.DisconnectAsync(true,stop.Token);Error.ForeColor=Color.ForestGreen;Error.Text="SMTP: защищённое соединение и вход работают. Письма не отправлялись.";}catch{Error.ForeColor=Color.Firebrick;Error.Text="Не удалось подключиться или войти. Проверьте SMTP, TLS и пароль.";}finally{test.Enabled=true;}};
    }
}

public sealed class ContactEditor:ClientDialog
{
    public ContactEditor(ArchiveStore store,Contact contact):base(contact.Id==0?"Новый контакт":"Изменить контакт",620,450)
    {
        var scope=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};scope.Items.Add(new BookChoice(null,"Общий справочник"));foreach(var a in store.Accounts())scope.Items.Add(new BookChoice(a.Id,a.Name));scope.SelectedItem=scope.Items.Cast<BookChoice>().First(b=>b.Id==contact.AccountId);
        var name=Box(contact.Name);var email=Box(contact.Email);var notes=Box(contact.Notes,true);Row("Справочник",scope);Row("Имя",name);Row("Email",email);Row("Заметки",notes,100);Cancel();Action("Сохранить",()=>{store.SaveContact(new(contact.Id,((BookChoice)scope.SelectedItem!).Id,name.Text,email.Text,notes.Text));DialogResult=DialogResult.OK;},true);
    }
}

public sealed class ContactsForm:AppForm
{
    public ContactsForm(ArchiveStore store,long? selected,Action<long?,string>? compose=null,bool picker=false)
    {
        Text=picker?"Выбрать получателя":"Справочники контактов";ClientSize=new(850,580);MinimumSize=new(620,440);Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;StartPosition=FormStartPosition.CenterParent;
        var toolbar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new(14),WrapContents=true};var books=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=245};books.Items.Add(new BookChoice(-1,"Все справочники"));books.Items.Add(new BookChoice(null,"Общий справочник"));foreach(var a in store.Accounts())books.Items.Add(new BookChoice(a.Id,a.Name+" + общие"));books.SelectedItem=books.Items.Cast<BookChoice>().FirstOrDefault(b=>b.Id==selected)??books.Items[0];var search=new TextBox{Width=220,PlaceholderText="Найти имя или email"};toolbar.Controls.AddRange([books,search]);
        var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None};var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new(14)};Controls.Add(grid);Controls.Add(toolbar);Controls.Add(actions);
        Contact? Current()=>grid.CurrentRow?.Tag as Contact;
        ClientVisuals.Grid(grid);
        void Reload(){var scope=(BookChoice)books.SelectedItem!;Text=(picker?"Выбор получателя — ":"Контакты — ")+scope.Label;var accounts=store.Accounts().ToDictionary(a=>a.Id,a=>a.Name);grid.Columns.Clear();grid.Columns.Add("Name","Имя");grid.Columns.Add("Email","Email");grid.Columns.Add("Book","Справочник");grid.Columns.Add("Notes","Заметки");foreach(var c in store.Contacts(scope.Id,true,scope.Id==-1).Where(c=>(c.Name+" "+c.Email+" "+c.Notes).Contains(search.Text,StringComparison.OrdinalIgnoreCase))){var i=grid.Rows.Add(c.Name,c.Email,c.AccountId.HasValue?accounts.GetValueOrDefault(c.AccountId.Value,"Неизвестный ящик"):"Общий",c.Notes);grid.Rows[i].Tag=c;}}
        void Button(string title,Action action){var b=new RoundedButton{Text=title};b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,AppBrand.Title("Ошибка"),MessageBoxButtons.OK,MessageBoxIcon.Warning);}};actions.Controls.Add(b);}
        Button("Добавить",()=>{var book=((BookChoice)books.SelectedItem!).Id;using var d=new ContactEditor(store,new(0,book>0?book:null,"","",""));d.ShowDialog(this);Reload();});Button("Изменить",()=>{if(Current() is {} c){using var d=new ContactEditor(store,c);d.ShowDialog(this);Reload();}});Button("Удалить",()=>{if(Current() is {} c&&MessageBox.Show(this,"Удалить контакт «"+c.Email+"»?",AppBrand.Title("Удаление контакта"),MessageBoxButtons.YesNo)==DialogResult.Yes){store.DeleteContact(c.Id);Reload();}});
        void Send(){if(Current() is {} c){if(picker){SelectedEmail=c.Email;DialogResult=DialogResult.OK;}else compose?.Invoke(((BookChoice)books.SelectedItem!).Id is >0?((BookChoice)books.SelectedItem!).Id:c.AccountId,c.Email);}}
        Button(picker?"Выбрать":"Написать",Send);grid.CellDoubleClick+=(_,_)=>Send();books.SelectedIndexChanged+=(_,_)=>Reload();search.TextChanged+=(_,_)=>Reload();Reload();
    }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? SelectedEmail {get;private set;}
}

public sealed class RuleEditor:ClientDialog
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public MailRule? Result {get;private set;}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ApplyExisting {get;private set;}
    public RuleEditor(ArchiveStore store,MailRule rule):base("Правило перемещения — "+store.Accounts().Single(a=>a.Id==rule.AccountId).Name,680,490)
    {
        var kind=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};kind.Items.AddRange(["Отправитель — точный email","Тема — целиком","Тема содержит"]);kind.SelectedIndex=rule.Kind switch{"sender"=>0,"subject"=>1,_=>2};var needle=Box(rule.Needle);var folders=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
        void Reload(long selected){folders.Items.Clear();foreach(var f in store.Folders().Where(f=>f.AccountId==rule.AccountId&&f.Path is not ("@local" or "@local/trash")))folders.Items.Add(new FolderChoice(f.Id,string.IsNullOrEmpty(f.DisplayName)?f.Path:f.DisplayName+" · "+f.Path));folders.SelectedItem=folders.Items.Cast<FolderChoice>().FirstOrDefault(f=>f.Id==selected);if(folders.SelectedIndex<0&&folders.Items.Count>0)folders.SelectedIndex=0;}
        Reload(rule.FolderId);var enabled=new CheckBox{Text="Правило включено",Checked=rule.Enabled,AutoSize=true};var existing=new CheckBox{Text="Также применить к существующим письмам",AutoSize=true};Row("Условие",kind);Row("Значение",needle);Row("Переместить в",folders);var create=new RoundedButton{Text="Новая папка",Width=155};Row("",create);Row("",enabled);Row("",existing);Row("",new Label{Text="Только этот ящик. Изменяется локальный архив. Письма, перемещённые вручную, сохраняют свою папку. При совпадении действует первое правило.",ForeColor=Palette.Muted},65);
        create.Click+=(_,_)=>{using var d=new NameDialog("Новая локальная папка","");if(d.ShowDialog(this)==DialogResult.OK)try{Reload(store.CreateLocalFolder(rule.AccountId,d.Value));}catch(Exception ex){Error.Text=ex.Message;}};
        Cancel();Action("Сохранить",()=>{if(folders.SelectedItem is not FolderChoice folder)throw new ArgumentException("Выберите папку.");var value=rule with{Kind=kind.SelectedIndex switch{0=>"sender",1=>"subject",_=>"contains"},Needle=needle.Text,FolderId=folder.Id,Enabled=enabled.Checked};var id=store.SaveRule(value);Result=value with{Id=id};ApplyExisting=existing.Checked;DialogResult=DialogResult.OK;},true);
    }
}

public sealed class RulesForm:AppForm
{
    public RulesForm(ArchiveStore store,long account)
    {
        Text="Правила перемещения — "+store.Accounts().Single(a=>a.Id==account).Name;Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;ClientSize=new(900,520);MinimumSize=new(650,400);StartPosition=FormStartPosition.CenterParent;var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new(14)};var note=new Label{Dock=DockStyle.Top,Height=60,Padding=new(18),Text="Первое совпадение определяет папку. Новые письма обрабатываются автоматически. Серверная почта не перемещается.",ForeColor=Palette.Muted};Controls.Add(grid);Controls.Add(note);Controls.Add(buttons);
        ClientVisuals.Grid(grid);
        void Reload(){grid.Columns.Clear();foreach(var (id,text) in new[]{("On","Включено"),("Kind","Условие"),("Needle","Значение"),("Folder","Папка")})grid.Columns.Add(id,text);var folders=store.Folders().ToDictionary(f=>f.Id,f=>string.IsNullOrEmpty(f.DisplayName)?f.Path:f.DisplayName);foreach(var rule in store.Rules(account)){var i=grid.Rows.Add(rule.Enabled?"Да":"Нет",rule.KindName,rule.Needle,folders.GetValueOrDefault(rule.FolderId,"Папка удалена"));grid.Rows[i].Tag=rule;}}
        MailRule? Current()=>grid.CurrentRow?.Tag as MailRule;
        void Edit(MailRule r){using var d=new RuleEditor(store,r);if(d.ShowDialog(this)==DialogResult.OK&&d.ApplyExisting)store.ApplyRules(account);Reload();}
        void Add(string title,Action action){var b=new RoundedButton{Text=title,Width=180};b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,AppBrand.Title("Ошибка"),MessageBoxButtons.OK,MessageBoxIcon.Warning);}};buttons.Controls.Add(b);}
        Add("Новое правило",()=>Edit(new(0,account,"contains","",0,true)));Add("Изменить",()=>{if(Current() is {} r)Edit(r);});Add("Удалить правило",()=>{if(Current() is {} r){store.DeleteRule(r);Reload();}});Add("Применить сейчас",()=>MessageBox.Show(this,$"Перемещено писем: {store.ApplyRules(account)}",AppBrand.Title("Правила перемещения")));Reload();
    }
}
