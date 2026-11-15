using MimeKit;

namespace MailArchive;

public sealed partial class MainForm
{
    readonly ContextMenuStrip clientMenu=new(){ShowImageMargin=false};
    readonly RoundedButton composeButton=Button("Написать"),clientButton=Button("Клиент ▾");
    readonly TabControl contentTabs=new(){Dock=DockStyle.Fill};readonly TabPage plainTab=new("Текст"),htmlTab=new("HTML · безопасный просмотр");readonly SafeHtmlView htmlView=new(){Dock=DockStyle.Fill};
    bool favoritesOnly;string tagFilter="",colorFilter="";long htmlMessageId;
    void InitializeClientUi(FlowLayoutPanel toolbar,FlowLayoutPanel readerActions)
    {
        composeButton.Width=105;composeButton.Primary=true;clientButton.Width=115;toolbar.Controls.Add(composeButton);toolbar.Controls.Add(clientButton);composeButton.Click+=(_,_)=>Compose(selectedAccount);clientButton.Click+=(_,_)=>clientMenu.Show(clientButton,new Point(0,clientButton.Height));clientMenu.Font=Font;
        ToolStripMenuItem Item(ToolStripItemCollection items,string title,Action action){var item=new ToolStripMenuItem(title);item.Click+=(_,_)=>Try(action);items.Add(item);return item;}
        addButton.Visible=editButton.Visible=importButton.Visible=false;
        toolbar.Controls.SetChildIndex(composeButton,1);
        Item(clientMenu.Items,"Добавить почтовый ящик…",AddAccount);Item(clientMenu.Items,"Настройки получения почты…",EditAccount);
        Item(clientMenu.Items,"SMTP, отправитель и подпись…",()=>{if(SelectedAccount() is {} a&&a.Protocol!="Локальный"){using var d=new SenderDialog(store,a);d.ShowDialog(this);}});
        var import=new ToolStripMenuItem("Импортировать письма…");clientMenu.Items.Add(import);import.Click+=async(_,_)=>await Import();clientMenu.Items.Add(new ToolStripSeparator());
        Item(clientMenu.Items,"Новое письмо…",()=>Compose(selectedAccount));Item(clientMenu.Items,"Черновики и результаты отправки…",ShowDrafts);Item(clientMenu.Items,"Справочники контактов…",()=>{using var form=new ContactsForm(store,selectedAccount,Compose);form.ShowDialog(this);});Item(clientMenu.Items,"Аналитическая панель…",()=>{using var form=new AnalyticsForm(store,selectedAccount);form.ShowDialog(this);});
        clientMenu.Items.Add(new ToolStripSeparator());var only=new ToolStripMenuItem("Только избранное"){CheckOnClick=true};clientMenu.Items.Add(only);only.CheckedChanged+=(_,_)=>{favoritesOnly=only.Checked;page=0;QueueSearch();};Item(clientMenu.Items,"Фильтр по тегу…",()=>{var value=dialogs.Rename(this,"Показать тег (пусто — все)",tagFilter);if(value!=null){tagFilter=value.Trim();page=0;QueueSearch();}});
        var colors=new ToolStripMenuItem("Фильтр по цвету");clientMenu.Items.Add(colors);AddColors(colors,(color)=>{colorFilter=color;page=0;QueueSearch();});Item(clientMenu.Items,"Сбросить метки-фильтры",()=>{only.Checked=false;tagFilter=colorFilter="";page=0;QueueSearch();});clientMenu.Items.Add(new ToolStripSeparator());Item(clientMenu.Items,"Безопасность и защита паролей…",()=>{using var form=new SecurityForm(store);form.ShowDialog(this);});
        treeMenu.Items.Add(new ToolStripSeparator());var write=Item(treeMenu.Items,"Отправить письмо с этого ящика…",()=>Compose(selectedAccount));var sender=Item(treeMenu.Items,"SMTP, отправитель и подпись…",()=>{var a=SelectedAccount();if(a!=null){using var d=new SenderDialog(store,a);d.ShowDialog(this);}});var contacts=Item(treeMenu.Items,"Справочник этого ящика…",()=>{using var d=new ContactsForm(store,selectedAccount,Compose);d.ShowDialog(this);});var rules=Item(treeMenu.Items,"Правила автоперемещения…",()=>{if(selectedAccount.HasValue){using var d=new RulesForm(store,selectedAccount.Value);d.ShowDialog(this);ReloadTree();QueueSearch();}});
        treeMenu.Opening+=(_,_)=>{var account=SelectedAccount();write.Enabled=sender.Enabled=operation==null&&account!=null&&account.Protocol!="Локальный";contacts.Enabled=rules.Enabled=selectedAccount.HasValue&&operation==null;};
        mailMenu.Items.Add(new ToolStripSeparator());Item(mailMenu.Items,"Ответить…",()=>Reply(false));Item(mailMenu.Items,"Переслать…",()=>Reply(true));Item(mailMenu.Items,"Добавить отправителя в контакты…",()=>{if(SelectedMailRow() is {} row){var address=InternetAddressList.TryParse(row.Sender,out var parsed)?parsed.Mailboxes.FirstOrDefault():null;using var d=new ContactEditor(store,new(0,store.MessageSelection([row.Id]).Single().AccountId,address?.Name??"",address?.Address??row.Sender,""));d.ShowDialog(this);}});
        var favorite=Item(mailMenu.Items,"Добавить / убрать избранное",()=>{});favorite.Click+=async(_,_)=>await ChangeMarks(favorite:!(SelectedMailRow()?.Favorite??false));var tags=Item(mailMenu.Items,"Теги…",()=>{});tags.Click+=async(_,_)=>{var value=dialogs.Rename(this,"Теги через запятую",SelectedMailRow()?.Tags??"");if(value!=null)await ChangeMarks(tags:value);};var markColor=new ToolStripMenuItem("Цвет письма");mailMenu.Items.Add(markColor);AddColors(markColor,color=>_ = ChangeMarks(color:color));
        var ruleMenu=new ToolStripMenuItem("Автоперемещение по этому письму");mailMenu.Items.Add(ruleMenu);foreach(var kind in new[]{"sender","subject","contains"}){var title=kind switch{"sender"=>"По email отправителя…","subject"=>"По точной теме…",_=>"По части темы…"};Item(ruleMenu.DropDownItems,title,()=>CreateRule(kind));}
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Favorite",HeaderText="★",Width=30,MinimumWidth=30,ReadOnly=true,SortMode=DataGridViewColumnSortMode.NotSortable,DefaultCellStyle=new(){Alignment=DataGridViewContentAlignment.MiddleCenter,ForeColor=Color.DarkGoldenrod,Padding=Padding.Empty}});grid.Columns["Favorite"]!.DisplayIndex=2;grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Tags",HeaderText="Теги",Width=120,ReadOnly=true});
        grid.CellDoubleClick+=async(_,e)=>{if(e.RowIndex>=0&&e.ColumnIndex>=0&&grid.Columns[e.ColumnIndex]?.Name=="Favorite")await ChangeMarks(favorite:!(SelectedMailRow()?.Favorite??false));};
        preview.Controls.Remove(body);plainTab.Controls.Add(body);htmlTab.Controls.Add(htmlView);contentTabs.TabPages.AddRange([plainTab,htmlTab]);preview.Controls.Add(contentTabs);contentTabs.BringToFront();contentTabs.SelectedIndexChanged+=async(_,_)=>{if(contentTabs.SelectedTab==htmlTab&&current!=null)await ShowHtml(current);};
        var reply=Button("Ответить");reply.Width=100;reply.Click+=(_,_)=>Reply(false);readerActions.Controls.Add(reply);FormClosed+=(_,_)=>clientMenu.Dispose();
    }
    Account? SelectedAccount()=>store.Accounts().FirstOrDefault(a=>a.Id==selectedAccount);
    void AddAccount(){if(operation!=null)return;using var dialog=new AccountDialog(null,store.ProtectCredential);if(dialog.ShowDialog(this)==DialogResult.OK){selectedAccount=store.SaveAccount(dialog.Result!);selectedFolder=null;ReloadTree();QueueSearch();}}
    void EditAccount(){if(operation!=null)return;var a=SelectedAccount();if(a==null){dialogs.Message(this,"Выберите ящик слева.");return;}using var dialog=new AccountDialog(a,store.ProtectCredential);if(dialog.ShowDialog(this)==DialogResult.OK){store.SaveAccount(dialog.Result!);ReloadTree();}}
    void Compose(long? account,string recipient=""){try{using var form=new ComposeForm(store,account,recipient);form.ShowDialog(this);ReloadTree();QueueSearch();}catch(Exception ex){ShowError(ex);}}
    void Reply(bool forward)
    {
        if(current==null)return;var selected=store.MessageSelection([current.Id]).Single();var address=forward?"":SenderAddress(current.Sender);var subject=(forward?"Fwd: ":"Re: ")+current.Subject;var quote="\r\n\r\n---------- Исходное письмо ----------\r\nОт: "+current.Sender+"\r\nТема: "+current.Subject+"\r\n\r\n"+current.Body;
        using var form=new ComposeForm(store,selected.AccountId,"",new(0,selected.AccountId,address,"","",subject,quote,[],"draft"));form.ShowDialog(this);ReloadTree();QueueSearch();
    }
    async Task ShowHtml(MailDetail detail)
    {
        var id=htmlMessageId=detail.Id;try{var html=await Task.Run(()=>{using var message=MimeMessage.Load(detail.RawPath);return message.HtmlBody??"<pre>"+System.Net.WebUtility.HtmlEncode(message.TextBody??detail.Body)+"</pre>";});if(current?.Id==id&&htmlMessageId==id&&!IsDisposed)await htmlView.ShowHtml(html);}catch{if(current?.Id==id)await htmlView.ShowHtml("<p>Не удалось прочитать HTML. Откройте вкладку «Текст».</p>");}
    }
    void AddColors(ToolStripMenuItem menu,Action<string> choose)
    {
        foreach(var (name,color) in new[]{("Без цвета",""),("Жёлтый","#FFF1C2"),("Зелёный","#DFF3E4"),("Синий","#DFECFF"),("Фиолетовый","#F1E4FF"),("Красный","#FFE2E2")}){var item=new ToolStripMenuItem(name);if(color.Length>0)item.BackColor=ColorTranslator.FromHtml(color);item.Click+=(_,_)=>choose(color);menu.DropDownItems.Add(item);}
    }
    async Task ChangeMarks(bool? favorite=null,string? tags=null,string? color=null)
    {
        if(operation!=null)return;var ids=ActionIds();if(ids.Length==0)return;try{await Task.Run(()=>store.SetMarks(ids,favorite,tags,color));await Task.Run(()=>MailboxFiles.RefreshReadStates(store));await Search();}catch(Exception ex){ShowError(ex);}
    }
    void PaintClientMarks(DataGridViewRow row,MailRow mail)
    {
        row.Cells["Favorite"].Value=mail.Favorite?"★":"☆";row.Cells["Favorite"].ToolTipText=mail.Favorite?"В избранном":"Добавить в избранное через ПКМ";row.Cells["Tags"].Value=mail.Tags;row.DefaultCellStyle.BackColor=string.IsNullOrEmpty(mail.Color)?Color.White:ColorTranslator.FromHtml(mail.Color);
    }
    void CreateRule(string kind)
    {
        if(SelectedMailRow() is not {} row)return;var account=store.MessageSelection([row.Id]).Single().AccountId;using var d=new RuleEditor(store,new(0,account,kind,kind=="sender"?SenderAddress(row.Sender):row.Subject,0,true));if(d.ShowDialog(this)==DialogResult.OK){if(d.ApplyExisting)store.ApplyRules(account);ReloadTree();QueueSearch();}
    }
    void ShowDrafts()
    {
        using var form=new AppForm{Text="Черновики и незавершённые отправки",ClientSize=new(850,480),Font=Font,StartPosition=FormStartPosition.CenterParent};var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false};list.Columns.Add("Ящик",220);list.Columns.Add("Тема",300);list.Columns.Add("Статус",150);var accounts=store.Accounts().ToDictionary(a=>a.Id,a=>a.Name);foreach(var d in store.Drafts(selectedAccount)){var item=new ListViewItem([accounts.GetValueOrDefault(d.AccountId,""),d.Subject,d.Status switch{"unknown"=>"Результат неизвестен","sending"=>"Отправка прервана","failed"=>"Не отправлено",_=>"Черновик"}]){Tag=d};list.Items.Add(item);}form.Controls.Add(list);var open=new RoundedButton{Text="Открыть",Dock=DockStyle.Bottom};form.Controls.Add(open);
        void Edit(){if(list.SelectedItems.Count==0)return;var draft=(MailDraft)list.SelectedItems[0].Tag!;using var composer=new ComposeForm(store,draft.AccountId,"",draft);composer.ShowDialog(form);form.Close();}open.Click+=(_,_)=>Edit();list.DoubleClick+=(_,_)=>Edit();form.ShowDialog(this);
    }
}
