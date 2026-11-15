namespace MailArchive;

public sealed class AccountDialog :AppForm
{
    readonly FieldBox name=new(), host=new(), login=new(), password=new(){UseSystemPasswordChar=true};
    readonly ComboBox protocol=new(){DropDownStyle=ComboBoxStyle.DropDownList},security=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    readonly NumericUpDown port=new(){Minimum=1,Maximum=65535,Value=993};
    readonly Account? original;
    readonly Label error=new(){AutoSize=true,MaximumSize=new(490,0),ForeColor=Color.FromArgb(180,45,60),Margin=new(0,0,0,12)};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Account? Result { get; private set; }
    public AccountDialog(Account? account=null,Func<string,string>? protect=null)
    {
        original=account; Text=account==null?"Добавление ящика":"Настройки ящика — "+account.Name; Font=new("Segoe UI",9.5f); AutoScaleMode=AutoScaleMode.Dpi;BackColor=Palette.Canvas;ForeColor=Palette.Ink;
        ClientSize=new(550,625); MinimumSize=new(460,550); StartPosition=FormStartPosition.CenterParent; MaximizeBox=false; MinimizeBox=false;
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(20),AutoScroll=true };
        layout.ColumnStyles.Add(new(SizeType.Percent,34)); layout.ColumnStyles.Add(new(SizeType.Percent,66)); Controls.Add(layout);
        protocol.Items.AddRange(["IMAP","POP3","Локальный"]); security.Items.AddRange(["SSL/TLS","STARTTLS"]);
        void Row(string label,Control control) { var row=layout.RowCount++; layout.RowStyles.Add(new(SizeType.AutoSize)); var l=new Label {Text=label,AutoSize=true,Margin=new(0,17,8,10),ForeColor=Palette.Muted};Control field=control is ComboBox or NumericUpDown?new InputFrame(control):control;field.Dock=DockStyle.Top;field.Margin=new(0,7,0,7);layout.Controls.Add(l,0,row); layout.Controls.Add(field,1,row); }
        Row("Название",name); Row("Протокол",protocol); Row("Сервер",host); Row("Порт",port); Row("Шифрование",security); Row("Логин / email",login); Row("Пароль приложения",password);
        var note=new Label { AutoSize=true,MaximumSize=new(490,0),ForeColor=Palette.Muted,Text="IMAP сохраняет папки сервера. POP3 — только входящие. Используйте пароль приложения, если этого требует почтовый сервис. Режим защиты пароля указан в меню «Клиент → Безопасность».",Margin=new(0,12,0,16) }; var nr=layout.RowCount++; layout.Controls.Add(note,0,nr); layout.SetColumnSpan(note,2);
        var er=layout.RowCount++;layout.Controls.Add(error,0,er);layout.SetColumnSpan(error,2);
        var buttons=new FlowLayoutPanel { AutoSize=true,Dock=DockStyle.Top,FlowDirection=FlowDirection.RightToLeft };
        var ok=new RoundedButton { Text="Сохранить",Primary=true }; var cancel=new RoundedButton { Text="Отмена",DialogResult=DialogResult.Cancel,CausesValidation=false };
        buttons.Controls.Add(ok); buttons.Controls.Add(cancel); var br=layout.RowCount++; layout.Controls.Add(buttons,0,br); layout.SetColumnSpan(buttons,2); AcceptButton=ok; CancelButton=cancel;
        protocol.SelectedIndexChanged+=(_,_)=> { var remote=protocol.Text!="Локальный"; host.Enabled=port.Enabled=security.Enabled=login.Enabled=password.Enabled=remote; if(account==null) port.Value=protocol.Text=="POP3"?995:993; };
        protocol.SelectedItem=account?.Protocol??"IMAP"; security.SelectedItem=account?.Security??"SSL/TLS";
        if(account!=null) { name.Text=account.Name; host.Text=account.Host; port.Value=account.Port; login.Text=account.Login; }
        password.PlaceholderText=account!=null&&!string.IsNullOrEmpty(account.Secret)?"Сохранён. Оставьте пустым, чтобы не менять":"Пароль приложения";
        ok.Click+=(_,_)=>
        {
            error.Text="";
            if(string.IsNullOrWhiteSpace(name.Text)) { error.Text="Укажите название ящика.";name.Focus();return; }
            if(protocol.Text!="Локальный" && (string.IsNullOrWhiteSpace(host.Text)||string.IsNullOrWhiteSpace(login.Text))) { error.Text="Укажите сервер и логин.";return; }
            if(original!=null && (host.Text.Trim()!=original.Host||login.Text.Trim()!=original.Login||protocol.Text!=original.Protocol)) { error.Text="Для другого сервера, логина или протокола создайте новый ящик.";return; }
            Result=new(account?.Id??0,name.Text.Trim(),protocol.Text,host.Text.Trim(),(int)port.Value,security.Text,login.Text.Trim(),string.IsNullOrEmpty(password.Text)?account?.Secret??"":(protect??Account.Protect)(password.Text)); DialogResult=DialogResult.OK;
        };
    }
}

public sealed class ImportDialog :AppForm
{
    readonly ComboBox account=new(){DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Top};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Account SelectedAccount => (Account)account.SelectedItem!;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Mode { get; private set; }="";
    public ImportDialog(List<Account> accounts,long? selected)
    {
        Text="Импорт писем"; Font=new("Segoe UI",9.5f); AutoScaleMode=AutoScaleMode.Dpi;BackColor=Palette.Canvas;ForeColor=Palette.Ink; ClientSize=new(540,450); MinimumSize=new(460,440); StartPosition=FormStartPosition.CenterParent; MaximizeBox=false; MinimizeBox=false;
        var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new(22),ColumnCount=1}; Controls.Add(panel);
        panel.Controls.Add(new Label {Text=accounts.Count>0?"Привязать импорт к ящику":"Сначала добавьте ящик для импорта",AutoSize=true,ForeColor=Palette.Muted}); panel.Controls.Add(new InputFrame(account){Dock=DockStyle.Top}); account.DataSource=accounts; account.SelectedItem=accounts.FirstOrDefault(a=>a.Id==selected)??accounts.FirstOrDefault();account.SelectedIndexChanged+=(_,_)=>{if(account.SelectedItem is Account a)Text="Импорт писем — "+a.Name;};if(account.SelectedItem is Account current)Text="Импорт писем — "+current.Name;
        foreach(var (label,mode) in new[]{("Выбрать EML / MBOX / MSG","files"),("Выбрать папку Thunderbird / EML","folder"),("Импортировать Outlook PST","pst")})
        { var b=new RoundedButton {Text=label,Dock=DockStyle.Top,Height=40,Margin=new(0,10,0,0),Enabled=accounts.Count>0}; panel.Controls.Add(b); b.Click+=(_,_)=>{if(account.SelectedItem is not Account)return;Mode=mode;DialogResult=DialogResult.OK;}; }
        panel.Controls.Add(new Label{Text="Папка импортируется с подпапками. PST требует классический Outlook и свободное место для рабочей копии. OST напрямую не поддерживается: экспортируйте в PST или используйте IMAP.",AutoSize=true,MaximumSize=new(450,0),Margin=new(0,16,0,0)});
        var cancel=new RoundedButton{Text="Отмена",DialogResult=DialogResult.Cancel,CausesValidation=false,Anchor=AnchorStyles.Right,Margin=new(0,12,0,0)};panel.Controls.Add(cancel);CancelButton=cancel;
    }
}
