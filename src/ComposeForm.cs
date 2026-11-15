namespace MailArchive;

public sealed class ComposeForm:AppForm
{
    readonly ArchiveStore store;
    readonly ComboBox account=new(){DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};
    readonly TextBox recipients=new(),cc=new(),bcc=new(),subject=new(),editor=new(){Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,Font=new("Segoe UI",11)};
    readonly TextBox signature=new(){ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,BackColor=Palette.Canvas,ForeColor=Palette.Muted};
    readonly CheckBox includeSignature=new(){Text="Добавлять подпись ящика",AutoSize=true,Checked=true};
    readonly ListBox files=new(){Dock=DockStyle.Fill,HorizontalScrollbar=true};
    readonly Label from=new(){AutoSize=true,ForeColor=Palette.Muted},status=new(){Dock=DockStyle.Bottom,Height=40,Padding=new(18,8,0,0),ForeColor=Palette.Muted};
    readonly RoundedButton send=new(){Text="Отправить",Primary=true},save=new(){Text="Черновик"};
    readonly FlowLayoutPanel tools=new(){Dock=DockStyle.Top,AutoSize=true,Padding=new(18,4,18,2)};
    long draftId;bool dirty,sent;bool loading=true;CancellationTokenSource? operation;
    public ComposeForm(ArchiveStore store,long? selected,string to="",MailDraft? draft=null)
    {
        this.store=store;Text="Новое письмо";Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;ForeColor=Palette.Ink;ClientSize=new(900,800);MinimumSize=new(650,570);StartPosition=FormStartPosition.CenterParent;
        var options=store.Accounts().Where(a=>a.Protocol!="Локальный").ToList();if(options.Count==0)throw new InvalidOperationException("Добавьте почтовый ящик.");account.Items.AddRange(options.Cast<object>().ToArray());account.SelectedItem=options.FirstOrDefault(a=>a.Id==(draft?.AccountId??selected))??options[0];
        var header=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Padding=new(18,12,18,4)};header.ColumnStyles.Add(new(SizeType.Absolute,105));header.ColumnStyles.Add(new(SizeType.Percent,100));
        void Row(string title,Control control,int height=32){var row=header.RowCount++;header.Controls.Add(new Label{Text=title,ForeColor=Palette.Muted,AutoSize=true,Margin=new(0,8,8,8)},0,row);control.Dock=DockStyle.Top;control.Height=height;control.Margin=new(0,3,0,5);header.Controls.Add(control,1,row);}
        Row("С ящика",account);Row("От кого",from);Row("Кому",recipients);Row("Копия",cc);Row("Скрытая копия",bcc);Row("Тема",subject);
        var contacts=new RoundedButton{Text="Контакты"};var attach=new RoundedButton{Text="Прикрепить"};var remove=new RoundedButton{Text="Убрать файл"};tools.Controls.AddRange([send,save,contacts,attach,remove,includeSignature]);
        var bodyPanel=new Panel{Dock=DockStyle.Fill,Padding=new(18,8,18,10)};bodyPanel.Controls.Add(editor);var signaturePanel=new Panel{Dock=DockStyle.Bottom,Height=95,Padding=new(18,6,18,8)};signaturePanel.Controls.Add(signature);var filePanel=new Panel{Dock=DockStyle.Bottom,Height=80,Padding=new(18,0,18,0)};filePanel.Controls.Add(files);Controls.Add(bodyPanel);Controls.Add(signaturePanel);Controls.Add(filePanel);Controls.Add(tools);Controls.Add(header);Controls.Add(status);
        void UpdateSender(){if(account.SelectedItem is not Account a)return;var settings=store.Sender(a.Id);from.Text=string.IsNullOrWhiteSpace(settings.DisplayName)?settings.FromAddress:$"{settings.DisplayName} <{settings.FromAddress}>";signature.Text=includeSignature.Checked?(string.IsNullOrWhiteSpace(settings.Signature)?"Подпись не настроена. Откройте SMTP и подпись в меню ящика.":settings.Signature.ReplaceLineEndings(Environment.NewLine)):"Подпись отключена";var names=new AutoCompleteStringCollection();names.AddRange(store.Contacts(a.Id).Select(c=>c.Email).ToArray());foreach(var box in new[]{recipients,cc,bcc}){box.AutoCompleteCustomSource=names;box.AutoCompleteMode=AutoCompleteMode.SuggestAppend;box.AutoCompleteSource=AutoCompleteSource.CustomSource;}dirty|=!loading;UpdateCaption();}
        account.SelectedIndexChanged+=(_,_)=>UpdateSender();includeSignature.CheckedChanged+=(_,_)=>UpdateSender();foreach(var box in new[]{recipients,cc,bcc,subject,editor})box.TextChanged+=(_,_)=>dirty|=!loading;
        recipients.Text=draft?.To??to;cc.Text=draft?.Cc??"";bcc.Text=draft?.Bcc??"";subject.Text=draft?.Subject??"";editor.Text=(draft?.Body??"").ReplaceLineEndings(Environment.NewLine);draftId=draft?.Id??0;includeSignature.Checked=draft?.Signature??true;if(draft!=null)files.Items.AddRange(draft.Attachments);filePanel.Visible=files.Items.Count>0;UpdateSender();loading=false;
        if(draft?.Status is "unknown" or "sending" or "connecting")status.Text="Предыдущая отправка могла состояться. Перед повтором проверьте доставку.";
        if(draft?.Status is "unknown" or "sending" or "connecting"){send.Enabled=save.Enabled=false;var copy=new RoundedButton{Text="Новая копия",Width=140};tools.Controls.Add(copy);copy.Click+=(_,_)=>{draftId=0;send.Enabled=save.Enabled=true;copy.Visible=false;dirty=true;status.Text="Создана новая копия. Отправляйте её только после проверки предыдущей доставки.";};}
        contacts.Click+=(_,_)=>{using var d=new ContactsForm(store,((Account)account.SelectedItem!).Id,null,true);if(d.ShowDialog(this)==DialogResult.OK){if(recipients.Text.Length>0)recipients.Text+=", ";recipients.Text+=d.SelectedEmail;}};
        attach.Click+=(_,_)=>{using var d=new OpenFileDialog{Multiselect=true,Title=AppBrand.Title("Добавление вложений")};if(d.ShowDialog(this)==DialogResult.OK){foreach(var path in d.FileNames)if(!files.Items.Contains(path))files.Items.Add(path);filePanel.Visible=files.Items.Count>0;dirty=true;}};remove.Click+=(_,_)=>{if(files.SelectedIndex>=0){files.Items.RemoveAt(files.SelectedIndex);filePanel.Visible=files.Items.Count>0;dirty=true;}};
        save.Click+=(_,_)=>Save();send.Click+=async(_,_)=>await Send();
        FormClosing+=(_,e)=>{if(operation!=null){e.Cancel=true;MessageBox.Show(this,"Дождитесь результата отправки. Повторная отправка автоматически не выполняется.",AppBrand.Title("Отправка письма"),MessageBoxButtons.OK,MessageBoxIcon.Information);return;}if(dirty){var answer=MessageBox.Show(this,"Сохранить письмо в черновиках?",AppBrand.Title("Сохранение черновика"),MessageBoxButtons.YesNoCancel);if(answer==DialogResult.Cancel)e.Cancel=true;else if(answer==DialogResult.Yes&&!Save())e.Cancel=true;}};
    }
    void UpdateCaption(){var sender=account.SelectedItem as Account;Text=(sent?"Письмо отправлено":draftId>0?"Черновик":"Новое письмо")+(string.IsNullOrWhiteSpace(subject.Text)?"":": "+subject.Text[..Math.Min(65,subject.Text.Length)])+(sender==null?"":" — "+sender.Name);}
    MailDraft Value()=>new(draftId,((Account)account.SelectedItem!).Id,recipients.Text,cc.Text,bcc.Text,subject.Text,editor.Text,files.Items.Cast<string>().ToArray(),"draft",includeSignature.Checked);
    bool Save(){try{draftId=store.SaveDraft(Value());dirty=false;status.Text="Черновик сохранён локально.";UpdateCaption();return true;}catch(Exception ex){status.Text=ex.Message;return false;}}
    async Task Send()
    {
        if(operation!=null)return;var wasDirty=dirty;bool persisted=false;
        try{var value=Value();using(var validation=SendingService.Build((Account)account.SelectedItem!,store.Sender(value.AccountId),value)){}draftId=store.SaveDraft(value);persisted=true;operation=new CancellationTokenSource(TimeSpan.FromMinutes(3));send.Enabled=save.Enabled=account.Enabled=false;status.Text="Отправка…";tools.Enabled=false;editor.ReadOnly=recipients.ReadOnly=cc.ReadOnly=bcc.ReadOnly=subject.ReadOnly=true;await new SendingService(store).Send(Value(),operation.Token);dirty=false;status.Text="SMTP подтвердил отправку. Копия сохранена в «Отправленные (клиент)».";sent=true;UpdateCaption();send.Visible=save.Visible=false;editor.ReadOnly=recipients.ReadOnly=cc.ReadOnly=bcc.ReadOnly=subject.ReadOnly=true;files.Enabled=includeSignature.Enabled=false;}
        catch(Exception ex){status.Text=ex.Message;dirty=persisted?false:wasDirty;}
        finally{operation?.Dispose();operation=null;send.Enabled=save.Enabled=account.Enabled=!sent;tools.Enabled=true;editor.ReadOnly=recipients.ReadOnly=cc.ReadOnly=bcc.ReadOnly=subject.ReadOnly=sent;}
    }
}
