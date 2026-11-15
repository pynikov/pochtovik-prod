using System.Diagnostics;
using System.Text.Json;

namespace MailArchive;

public sealed partial class MainForm :AppForm
{
    readonly ArchiveStore store;
    readonly ArchiveDialogs dialogs;
    readonly ArchiveTreeView tree=new(){Dock=DockStyle.Fill,HideSelection=false,BorderStyle=BorderStyle.None,BackColor=Palette.Canvas,ForeColor=Palette.Ink,FullRowSelect=true,ShowLines=false,ShowRootLines=true,ItemHeight=29,Indent=16};
    readonly FieldBox search=new(){PlaceholderText="Поиск в письмах…",Width=290};
    readonly FieldBox sender=new(){PlaceholderText="Отправитель",Width=176},subject=new(){PlaceholderText="Тема содержит",Width=176};
    readonly ModePicker view=new();
    readonly FlowLayoutPanel filters=new(){Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Padding=new(0,2,0,8)};
    readonly AttachmentFilter attachments=new();
    readonly DateField from=new(),to=new();
    readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,MultiSelect=true,SelectionMode=DataGridViewSelectionMode.FullRowSelect,RowHeadersVisible=false,AutoGenerateColumns=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
    readonly HashSet<long> marked=new();bool updatingMarks,mailMutationInProgress;
    readonly FlowLayoutPanel selectionBar=new(){Dock=DockStyle.Top,AutoSize=true,WrapContents=true,BackColor=Color.White,Padding=new(6,5,0,0)};
    readonly Label selectionCount=new(){AutoSize=true,Margin=new(4,10,12,0),ForeColor=Palette.Ink};
    readonly List<Control> selectionOnly=new();
    int selectionVersion;
    readonly RichTextBox body=new(){Dock=DockStyle.Fill,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,ForeColor=Palette.Ink,Font=new("Segoe UI",10.5f),DetectUrls=false,WordWrap=true};
    readonly TextBox mailHeader=new(){Dock=DockStyle.Top,Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Color.White,ForeColor=Palette.Ink,Height=108,ScrollBars=ScrollBars.Vertical};
    readonly Label subjectTitle=new(){Dock=DockStyle.Top,Height=58,Font=new("Segoe UI Semibold",14),ForeColor=Palette.Ink,AutoEllipsis=true,Padding=new(0,10,0,8)};
    readonly FlowLayoutPanel attachmentPanel=new(){Dock=DockStyle.Bottom,Height=0,AutoSize=false,WrapContents=true,MaximumSize=new(0,150),AutoScroll=true,Padding=new(0,8,0,0),BackColor=Color.White};
    readonly SplitContainer outer=new(){Dock=DockStyle.Fill,FixedPanel=FixedPanel.Panel1,SplitterWidth=12,BackColor=Palette.Canvas},reader=new(){Dock=DockStyle.Fill,SplitterWidth=12,BackColor=Palette.Canvas};
    readonly Panel preview=new(){Dock=DockStyle.Fill,Padding=new(20),BackColor=Color.White};
    readonly Label status=new(){AutoSize=false,Dock=DockStyle.Fill,Text="Готово",TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},pageLabel=new(){AutoSize=true,Margin=new(8,12,8,3)};
    readonly FlowLayoutPanel paging=new(){Dock=DockStyle.Right,Width=340,WrapContents=false,FlowDirection=FlowDirection.LeftToRight};
    readonly ProgressBar progressBar=new(){Width=160,Height=18,Visible=false,Margin=new(6,7,6,3)};
    readonly RoundedButton syncButton=Button("Синхронизация"),importButton=Button("Импорт писем"),editButton=Button("Настройки"),addButton=Button("Добавить ящик"),cancelButton=Button("Отменить"),backButton=Button("← К списку"),next=Button("Вперёд →"),previous=Button("← Назад");
    readonly RoundedButton originalButton=Button("Исходный MSG");
    readonly RoundedButton readButton=Button("Прочитано"),unreadButton=Button("Не прочитано"),readAllButton=Button("Прочитать все");
    readonly Font unreadFont=new("Segoe UI",9.25f,FontStyle.Bold);
    readonly ToolTip readTips=new();
    readonly RoundedButton foldersButton=Button("Папки");
    readonly RoundedButton manageButton=Button("Управление ▾");
    readonly ContextMenuStrip treeMenu=new(){ShowImageMargin=false};
    readonly CheckBox deleteAfterSync=new(){Text="Удалять с сервера после сохранения (IMAP)",AutoSize=true,Checked=false,Margin=new(0,10,8,8),AccessibleName="Удалять с сервера после сохранения"};
    readonly RoundedButton syncOptionsButton=Button("▾");
    readonly ContextMenuStrip syncMenu=new(){ShowImageMargin=false},mailMenu=new(){ShowImageMargin=false};
    string? exactSenderAddress;
    readonly System.Windows.Forms.Timer debounce=new(){Interval=350},progressTimer=new(){Interval=200};
    long? selectedAccount,selectedFolder; int page,searchVersion; long count; bool loadingTree,narrow,showingMessage,sideOpen; CancellationTokenSource? operation; MailDetail? current; JobProgress? pendingProgress;
    RoundedButton? copyButton;
    static RoundedButton Button(string text)=>new(){Text=text};
    public MainForm(ArchiveStore store,ArchiveDialogs? dialogs=null)
    {
        this.store=store;this.dialogs=dialogs??new ArchiveDialogs(); Text="Почтовый архив"; Font=new("Segoe UI",9.5f); AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new(96,96);
        ClientSize=new(1400,850); MinimumSize=new(660,520); StartPosition=FormStartPosition.CenterScreen; BackColor=Palette.Canvas;ForeColor=Palette.Ink;
        var main=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new(18,18,18,8)};
        main.ColumnStyles.Add(new(SizeType.Percent,100)); main.RowStyles.Add(new(SizeType.AutoSize));main.RowStyles.Add(new(SizeType.AutoSize));main.RowStyles.Add(new(SizeType.Percent,100));main.RowStyles.Add(new(SizeType.Absolute,46)); Controls.Add(main);
        var toolbar=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Padding=new(0,0,0,8)};
        var title=new Panel{Size=new(228,42),Margin=new(0,0,18,8)};title.Controls.Add(new Label{Text="Почтовый архив",Font=new("Segoe UI Semibold",17),ForeColor=Palette.Ink,AutoSize=true,Location=new(0,-4)});title.Controls.Add(new Label{Text="Ваша почта. Всегда под рукой.",Font=new("Segoe UI",9),ForeColor=Palette.Muted,AutoSize=true,Location=new(1,27)});
        view.Items.AddRange(["С просмотром","Компактный список"]);view.SelectedIndex=0;
        var syncGroup=new Panel{Size=new(172,46),Margin=new(0,0,8,0)};syncButton.Location=Point.Empty;syncOptionsButton.Size=new(36,38);syncOptionsButton.Location=new(132,0);syncGroup.Controls.AddRange([syncButton,syncOptionsButton]);
        var deleteOption=new ToolStripMenuItem("Удалять с сервера после сохранения (IMAP)"){CheckOnClick=true};syncMenu.Items.Add(deleteOption);syncMenu.Font=Font;
        deleteOption.CheckedChanged+=(_,_)=>deleteAfterSync.Checked=deleteOption.Checked;deleteAfterSync.CheckedChanged+=(_,_)=>{deleteOption.Checked=deleteAfterSync.Checked;syncButton.Text=deleteAfterSync.Checked?"Скачать и удалить":"Синхронизация";};
        syncOptionsButton.AccessibleName="Параметры синхронизации";syncOptionsButton.Click+=(_,_)=>syncMenu.Show(syncOptionsButton,new Point(0,syncOptionsButton.Height));syncMenu.Opening+=(_,_)=>deleteOption.Enabled=operation==null;
        toolbar.Controls.AddRange([title,view,foldersButton,addButton,editButton,manageButton,syncGroup,importButton,cancelButton]); cancelButton.Visible=false; ((RoundedButton)syncButton).Primary=true; main.Controls.Add(toolbar,0,0);
        Control Labeled(string caption,Control field){var panel=new Panel{Size=new(field.Width,62),Margin=new(0,0,8,8)};panel.Controls.Add(new Label{Text=caption,AutoSize=false,Size=new(field.Width,20),Location=new(1,0),Font=new("Segoe UI",9),ForeColor=Palette.Muted});field.Location=new(0,24);field.Margin=Padding.Empty;panel.Controls.Add(field);return panel;}
        search.PlaceholderText="Текст или слова из письма";sender.PlaceholderText="Имя или адрес";subject.PlaceholderText="Слова в теме";
        filters.Controls.AddRange([Labeled("Поиск по письмам",search),Labeled("Отправитель",sender),Labeled("Тема письма",subject),Labeled("Вложения",attachments),Labeled("Дата с",from),Labeled("Дата по",to)]);
        var reset=Button("Сбросить");reset.Width=100; filters.Controls.Add(Labeled("",reset)); main.Controls.Add(filters,0,1);
        main.Controls.Add(outer,0,2); outer.Panel1.Controls.Add(tree); outer.Panel2.Controls.Add(reader); reader.Panel1.Controls.Add(grid); reader.Panel2.Controls.Add(preview);
        readButton.AccessibleName="Пометить выбранные письма прочитанными";unreadButton.AccessibleName="Пометить выбранные письма непрочитанными";
        readTips.SetToolTip(readButton,"Пометить выбранные или отмеченные письма прочитанными (Ctrl+Q)");readTips.SetToolTip(unreadButton,"Пометить выбранные или отмеченные письма непрочитанными (Ctrl+U)");readTips.SetToolTip(readAllButton,"Пометить прочитанными все письма текущего списка, на всех страницах, с учётом папки и фильтров");
        readButton.Click+=async(_,_)=>await MarkRead(true);unreadButton.Click+=async(_,_)=>await MarkRead(false);readAllButton.Click+=async(_,_)=>await MarkRead(true,true);
        RoundedButton moveSelected=Button("Переместить"),trashSelected=Button("Удалить"),restoreSelected=Button("Восстановить"),clearSelected=Button("Снять выбор");selectionOnly.AddRange([selectionCount,moveSelected,trashSelected,restoreSelected,clearSelected]);foreach(var control in selectionOnly)control.Visible=false;selectionBar.Controls.AddRange([selectionCount,moveSelected,trashSelected,restoreSelected,clearSelected,readButton,unreadButton,readAllButton]);reader.Panel1.Controls.Add(selectionBar);
        moveSelected.Click+=async(_,_)=>await MoveMarked();trashSelected.Click+=async(_,_)=>await MutateMail("trash");restoreSelected.Click+=async(_,_)=>await MutateMail("restore");clearSelected.Click+=(_,_)=>ClearMarks();
        var navTitle=new Label {Text="ЯЩИКИ И ПАПКИ",Dock=DockStyle.Top,Height=38,Padding=new(7,10,0,0),ForeColor=Palette.Muted,BackColor=tree.BackColor,Font=new("Segoe UI Semibold",8.5f)}; outer.Panel1.Controls.Add(navTitle);
        tree.DrawNode+=DrawTreeNode;
        var renameItem=new ToolStripMenuItem("Переименовать…");var deleteItem=new ToolStripMenuItem("Удалить из локального архива…");var createItem=new ToolStripMenuItem("Создать папку…");treeMenu.Items.AddRange([createItem,renameItem,deleteItem]);treeMenu.Font=Font;
        tree.ContextMenuStrip=treeMenu;tree.NodeMouseClick+=(_,e)=>{if(e.Button==MouseButtons.Right)tree.SelectedNode=e.Node;};
        treeMenu.Opening+=(_,_)=>{createItem.Enabled=renameItem.Enabled=deleteItem.Enabled=operation==null&&tree.SelectedNode?.Tag is Account or Folder;};
        createItem.Click+=async(_,_)=>{if(operation!=null)return;var tag=tree.SelectedNode?.Tag;var account=tag switch{Account a=>a.Id,Folder f=>f.AccountId,_=>0};if(account==0)return;var name=this.dialogs.Rename(this,"Новая локальная папка","");if(name==null)return;try{selectedAccount=account;selectedFolder=store.CreateLocalFolder(account,name,tag is Folder {IsLocal:true} f&&f.Path!="@local/trash"?f.Id:null);await Task.Run(()=>MailboxFiles.RefreshAll(store));ReloadTree();QueueSearch();}catch(Exception ex){ShowError(ex);}};
        renameItem.Click+=async(_,_)=>await RenameSelected();deleteItem.Click+=async(_,_)=>await DeleteSelected();manageButton.Click+=(_,_)=>treeMenu.Show(manageButton,new Point(0,manageButton.Height));
        mailHeader.ForeColor=Palette.Muted;mailHeader.Font=new("Segoe UI",9);mailHeader.Height=88;
        preview.Controls.Add(body); preview.Controls.Add(mailHeader);preview.Controls.Add(subjectTitle); preview.Controls.Add(attachmentPanel);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true}; var export=Button("Сохранить EML"); var copy=Button("Копировать");copyButton=copy; actions.Controls.AddRange([backButton,export,copy,originalButton]); preview.Controls.Add(actions); backButton.Visible=false;originalButton.Visible=false;
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Attach",HeaderText="📎",ToolTipText="Скрепка — у письма есть вложения",FillWeight=7,MinimumWidth=30});
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Sender",HeaderText="От кого",FillWeight=30,MinimumWidth=80});
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Subject",HeaderText="Тема",FillWeight=48,MinimumWidth=110});
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Date",HeaderText="Дата",FillWeight=22,MinimumWidth=100});
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Account",HeaderText="Ящик",FillWeight=20,MinimumWidth=80});
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Folder",HeaderText="Папка",FillWeight=24,MinimumWidth=80});
        foreach(DataGridViewColumn column in grid.Columns)column.ReadOnly=true;
        grid.Columns.Add(new DataGridViewCheckBoxColumn{Name="Marked",HeaderText="Выбрать на странице",Width=34,MinimumWidth=30,ReadOnly=false,SortMode=DataGridViewColumnSortMode.NotSortable,HeaderCell=new SelectionHeader(),DefaultCellStyle=new DataGridViewCellStyle{NullValue=false,Alignment=DataGridViewContentAlignment.MiddleCenter,Padding=Padding.Empty}});grid.Columns["Marked"]!.DisplayIndex=0;
        grid.Columns.Add(new DataGridViewTextBoxColumn{Name="Unread",HeaderText="",ToolTipText="Синий кружок — непрочитанное письмо",Width=28,MinimumWidth=28,ReadOnly=true,SortMode=DataGridViewColumnSortMode.NotSortable,DefaultCellStyle=new DataGridViewCellStyle{Alignment=DataGridViewContentAlignment.MiddleCenter,ForeColor=Palette.Accent,SelectionForeColor=Palette.Accent,Padding=Padding.Empty}});grid.Columns["Unread"]!.DisplayIndex=1;
        grid.CellBeginEdit+=(_,e)=>{if(grid.Columns[e.ColumnIndex].Name!="Marked"||operation!=null)e.Cancel=true;};
        grid.CurrentCellDirtyStateChanged+=(_,_)=>{if(grid.IsCurrentCellDirty&&grid.CurrentCell?.OwningColumn?.Name=="Marked")grid.CommitEdit(DataGridViewDataErrorContexts.Commit);};
        grid.CellValueChanged+=(_,e)=>{if(updatingMarks||e.RowIndex<0||e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!="Marked"||grid.Rows[e.RowIndex].Tag is not MailRow row)return;if(grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value is true)marked.Add(row.Id);else marked.Remove(row.Id);UpdateSelectionBar();};
        grid.ColumnHeaderMouseClick+=(_,e)=>{if(e.ColumnIndex==grid.Columns["Marked"]!.Index)MarkPage();};
        grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;grid.Columns[0].Width=32;grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;grid.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;grid.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;grid.Columns[3].Width=118;grid.Columns[3].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;grid.Columns[4].Width=135;grid.Columns[4].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;grid.Columns[5].Width=158;grid.Columns[5].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        grid.RowTemplate.Height=29; grid.ColumnHeadersHeight=36;grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing; grid.EnableHeadersVisualStyles=false;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor=Color.White;grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Color.White; grid.ColumnHeadersDefaultCellStyle.ForeColor=Palette.Muted;grid.ColumnHeadersDefaultCellStyle.Font=new("Segoe UI Semibold",9);grid.DefaultCellStyle.Font=new("Segoe UI",9.25f);grid.DefaultCellStyle.Padding=new(5,0,5,0);grid.DefaultCellStyle.ForeColor=Palette.Ink;grid.DefaultCellStyle.SelectionBackColor=Palette.Selected; grid.DefaultCellStyle.SelectionForeColor=Palette.Ink; grid.GridColor=Color.FromArgb(241,243,248);
        grid.CellPainting+=PaintMailCell;
        var readMail=new ToolStripMenuItem("Пометить прочитанным"){ShortcutKeys=Keys.Control|Keys.Q};var unreadMail=new ToolStripMenuItem("Пометить непрочитанным"){ShortcutKeys=Keys.Control|Keys.U};var readAllMail=new ToolStripMenuItem("Прочитать все в текущем списке");
        readMail.Click+=async(_,_)=>await MarkRead(true);unreadMail.Click+=async(_,_)=>await MarkRead(false);readAllMail.Click+=async(_,_)=>await MarkRead(true,true);
        var findSender=new ToolStripMenuItem("Найти все письма от отправителя");mailMenu.Items.Add(findSender);mailMenu.Font=Font;grid.ContextMenuStrip=mailMenu;
        ToolStripMenuItem moveMail=new("Переместить в папку…"),trashMail=new("Удалить в «Удалённые»"),restoreMail=new("Восстановить"),permanentMail=new("Удалить навсегда…"),markPage=new("Отметить все на странице"),markAll=new("Отметить все найденные"),unmark=new("Снять все отметки");
        mailMenu.Items.AddRange([new ToolStripSeparator(),readMail,unreadMail,readAllMail,new ToolStripSeparator(),moveMail,trashMail,restoreMail,permanentMail,new ToolStripSeparator(),markPage,markAll,unmark]);
        moveMail.Click+=async(_,_)=>await MoveMarked();trashMail.Click+=async(_,_)=>await MutateMail("trash");restoreMail.Click+=async(_,_)=>await MutateMail("restore");permanentMail.Click+=async(_,_)=>await MutateMail("permanent");markPage.Click+=(_,_)=>MarkPage();markAll.Click+=async(_,_)=>await MarkAllFound();unmark.Click+=(_,_)=>ClearMarks();
        grid.CellMouseDown+=(_,e)=>{if(e.Button==MouseButtons.Right&&e.RowIndex>=0){if(!grid.Rows[e.RowIndex].Selected){grid.ClearSelection();grid.Rows[e.RowIndex].Selected=true;}grid.CurrentCell=grid.Rows[e.RowIndex].Cells[Math.Max(0,e.ColumnIndex)];}};
        mailMenu.Opening+=(_,e)=>{var row=SelectedMailRow();if(row==null){e.Cancel=true;return;}findSender.Text="Найти все письма от "+SenderAddress(row.Sender);var ids=ActionIds();readMail.Enabled=unreadMail.Enabled=operation==null&&ids.Length>0;readAllMail.Enabled=operation==null&&count>0;var state=store.MessageSelection(ids);moveMail.Enabled=trashMail.Enabled=operation==null&&ids.Length>0;restoreMail.Enabled=operation==null&&state.Any(m=>m.InTrash);permanentMail.Enabled=operation==null&&state.Count>0&&state.All(m=>m.InTrash);markAll.Text=$"Отметить все найденные ({count:N0})";unmark.Enabled=marked.Count>0;};
        findSender.Click+=(_,_)=>{var row=SelectedMailRow();if(row!=null)FindSenderAddress(SenderAddress(row.Sender));};
        var footer=new Panel {Dock=DockStyle.Fill}; footer.Controls.Add(status);
        previous.Width=next.Width=92;status.ForeColor=Palette.Muted;status.Font=new("Segoe UI",8.5f);
        paging.Controls.AddRange([progressBar,previous,pageLabel,next]);footer.Controls.Add(paging);main.Controls.Add(footer,0,3);
        tree.AfterSelect+=(_,e)=> { if(loadingTree) return; selectedAccount=e.Node?.Tag switch {Account a=>a.Id,Folder f=>f.AccountId,_=>null}; selectedFolder=(e.Node?.Tag as Folder)?.Id; page=0;sideOpen=false;LayoutReader();QueueSearch(); };
        foreach(var box in new[]{search,sender,subject}) box.TextChanged+=(_,_)=>{page=0;QueueSearch();}; attachments.CheckedChanged+=(_,_)=>{page=0;QueueSearch();}; from.ValueChanged+=(_,_)=>{page=0;QueueSearch();}; to.ValueChanged+=(_,_)=>{page=0;QueueSearch();};
        sender.TextChanged+=(_,_)=>exactSenderAddress=null;
        debounce.Tick+=async(_,_)=>{debounce.Stop();await Search();}; progressTimer.Tick+=(_,_)=>{if(pendingProgress is {} p) { status.Text=p.Text; progressBar.Style=p.Total>0?ProgressBarStyle.Continuous:ProgressBarStyle.Marquee; if(p.Total>0) progressBar.Value=(int)Math.Clamp(100L*p.Done/p.Total,0,100);pendingProgress=null;} };
        previous.Click+=async(_,_)=>{if(page>0){page--;await Search();}}; next.Click+=async(_,_)=>{if((page+1)*150<count){page++;await Search();}};
        grid.SelectionChanged+=async(_,_)=>await LoadSelected(false); grid.CellDoubleClick+=async(_,e)=>{if(e.ColumnIndex>=0&&grid.Columns[e.ColumnIndex].Name is not ("Marked" or "Favorite"))await LoadSelected(true);}; grid.KeyDown+=async(_,e)=>{if(e.KeyCode==Keys.Enter){e.Handled=e.SuppressKeyPress=true;await LoadSelected(true);}else if(e.Control&&(e.KeyCode==Keys.Q||e.KeyCode==Keys.U)){e.Handled=e.SuppressKeyPress=true;await MarkRead(e.KeyCode==Keys.Q);}else if(e.KeyCode==Keys.Delete){e.Handled=e.SuppressKeyPress=true;await MutateMail(e.Shift?"permanent":"trash");}else if(e.Control&&e.KeyCode==Keys.A){e.Handled=e.SuppressKeyPress=true;MarkPage();}else if(e.KeyCode==Keys.Space&&grid.CurrentRow?.Tag is MailRow row){e.Handled=e.SuppressKeyPress=true;grid.CurrentRow.Cells["Marked"].Value=!marked.Contains(row.Id);}};
        backButton.Click+=(_,_)=>{showingMessage=false;LayoutReader();};
        foldersButton.Click+=(_,_)=>{sideOpen=!sideOpen;LayoutReader();};
        view.SelectedIndexChanged+=(_,_)=>{showingMessage=false;grid.RowTemplate.Height=view.SelectedIndex==1?24:29;foreach(DataGridViewRow row in grid.Rows)row.Height=grid.RowTemplate.Height;LayoutReader();};
        addButton.Click+=(_,_)=>AddAccount();
        editButton.Click+=(_,_)=>EditAccount();
        syncButton.Click+=async(_,_)=>
        {
            var a=store.Accounts().FirstOrDefault(a=>a.Id==selectedAccount);if(a==null){this.dialogs.Message(this,"Выберите ящик слева или добавьте новый.");return;}
            var clean=deleteAfterSync.Checked;
            if(clean&&a.Protocol!="IMAP"){this.dialogs.Message(this,"Режим удаления после сохранения доступен для IMAP. Для POP3 используйте обычную выгрузку.");return;}
            if(clean&&!this.dialogs.ConfirmServerCleanup(this,a.Name))return;
            await Job(async(p,ct)=>{var result=await new SyncService(store).Run(a,p,ct);if(clean){if(result.Errors>0)throw new InvalidOperationException("При загрузке были ошибки. Сервер не очищался.");await Task.Run(()=>MailboxFiles.RefreshAll(store,ct,p),ct);var removed=await new ServerCleanupService().RunAsync(store,a,p,ct);store.Log($"Подтверждённое удаление с сервера: {removed} писем.");}return result;});
        };
        importButton.Click+=async(_,_)=>await Import(); cancelButton.Click+=(_,_)=>{operation?.Cancel();status.Text="Остановка после текущей операции…";};
        reset.Click+=(_,_)=>{favoritesOnly=false;tagFilter=colorFilter="";foreach(var item in clientMenu.Items.OfType<ToolStripMenuItem>().Where(i=>i.Text=="Только избранное"))item.Checked=false;search.Clear();sender.Clear();subject.Clear();attachments.Checked=false;from.Checked=false;to.Checked=false;page=0;QueueSearch();};
        export.Click+=(_,_)=>{if(current==null)return;var path=this.dialogs.Save(this,"eml",SafeName(current.Subject)+".eml");if(path!=null)Try(()=>File.Copy(current.RawPath,path,true));};
        copy.Click+=(_,_)=>{if(current!=null)Try(()=>this.dialogs.CopyText(current.Body.Length>0?current.Body:" "));};
        originalButton.Click+=(_,_)=>{if(current==null)return;var raw=store.OriginalMsg(current.Id);if(raw==null)return;var path=this.dialogs.Save(this,"msg",SafeName(current.Subject)+".msg");if(path!=null)Try(()=>File.Copy(raw,path,true));};
        InitializeClientUi(toolbar,actions);
        InitializeAllMailboxCleanup(toolbar);
        Resize+=(_,_)=>ScheduleReaderLayout(); Shown+=async(_,_)=>{LayoutReader();ReloadTree();await Search();try{await Task.Run(()=>MailboxFiles.RefreshAll(store));}catch(Exception ex){store.Log("Файлы ящиков: "+ex.Message);}};
        FormClosing+=(_,e)=>{if(operation!=null){operation.Cancel();e.Cancel=true;MessageBox.Show(this,"Останавливаю загрузку. Дождитесь завершения, затем закройте окно.",AppBrand.Title("Завершение операции"),MessageBoxButtons.OK,MessageBoxIcon.Information);}};
        FormClosed+=(_,_)=>{debounce.Dispose();progressTimer.Dispose();treeMenu.Dispose();mailMenu.Dispose();syncMenu.Dispose();deleteAfterSync.Dispose();readTips.Dispose();unreadFont.Dispose();try{File.WriteAllText(Path.Combine(store.Root,"view.json"),JsonSerializer.Serialize(new ViewState(view.SelectedIndex,selectedAccount)));}catch{}};
        try{var path=Path.Combine(store.Root,"view.json");if(File.Exists(path)){var saved=JsonSerializer.Deserialize<ViewState>(File.ReadAllText(path));if(saved!=null){view.SelectedIndex=Math.Clamp(saved.Mode,0,1);selectedAccount=saved.Account;}}}catch{}
    }
    void DrawTreeNode(object? sender,DrawTreeNodeEventArgs e)
    {
        if(e.Node==null)return;var selected=e.Node==tree.SelectedNode;var row=new Rectangle(0,e.Bounds.Y,tree.ClientSize.Width,tree.ItemHeight);var rect=new Rectangle(3,e.Bounds.Y+1,Math.Max(1,tree.ClientSize.Width-8),tree.ItemHeight-3);
        using(var background=new SolidBrush(tree.BackColor))e.Graphics.FillRectangle(background,row);
        if(selected){e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using var path=Palette.Round(rect,7);using var fill=new SolidBrush(Palette.Selected);e.Graphics.FillPath(fill,path);}
        var x=22+e.Node.Level*16;var y=e.Bounds.Y+(tree.ItemHeight-12)/2;
        if(e.Node.Nodes.Count>0){var gx=x-14;var gy=e.Bounds.Y+tree.ItemHeight/2;using var glyph=new SolidBrush(Palette.Muted);e.Graphics.FillPolygon(glyph,e.Node.IsExpanded?new[]{new Point(gx-3,gy-2),new Point(gx+3,gy-2),new Point(gx,gy+2)}:new[]{new Point(gx-2,gy-3),new Point(gx-2,gy+3),new Point(gx+2,gy)});}
        using(var pen=new Pen(selected?Palette.Accent:Palette.Muted,1.3f))
        {
            if(e.Node.Tag is Account||e.Node.Tag==null){e.Graphics.DrawRectangle(pen,x,y,13,10);e.Graphics.DrawLine(pen,x,y,x+6,y+5);e.Graphics.DrawLine(pen,x+6,y+5,x+13,y);}
            else{e.Graphics.DrawRectangle(pen,x,y+3,13,8);e.Graphics.DrawLine(pen,x,y+3,x,y);e.Graphics.DrawLine(pen,x,y,x+6,y);e.Graphics.DrawLine(pen,x+6,y,x+8,y+3);}
        }
        var unread=e.Node.Tag is Folder folder?folder.Unread:0;
        var badge=unread>0?unread.ToString("N0"):"";
        var badgeWidth=unread>0?TextRenderer.MeasureText(badge,unreadFont).Width+12:0;
        TextRenderer.DrawText(e.Graphics,e.Node.Text,tree.Font,new Rectangle(x+23,e.Bounds.Y,Math.Max(1,tree.Width-x-28-badgeWidth),tree.ItemHeight-2),selected?Palette.Accent:Palette.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(unread>0)TextRenderer.DrawText(e.Graphics,badge,unreadFont,new Rectangle(tree.ClientSize.Width-badgeWidth-6,e.Bounds.Y,badgeWidth,tree.ItemHeight-2),Palette.Accent,TextFormatFlags.VerticalCenter|TextFormatFlags.Right|TextFormatFlags.SingleLine);
    }
    void QueueSearch(){ClearMarks();debounce.Stop();debounce.Start();}
    async Task Search()
    {
        var version=++searchVersion;
        var f=CurrentFilter();
        if(f.From>f.To){status.Text="Дата «С» должна быть раньше даты «По».";return;}
        try
        {
            var requestedPage=page;var result=await Task.Run(()=>store.Search(f,requestedPage)); if(version!=searchVersion||IsDisposed)return;
            if(requestedPage>0&&result.Rows.Count==0)
            {
                page=(int)Math.Max(0,(result.Count-1)/150);requestedPage=page;
                result=await Task.Run(()=>store.Search(f,requestedPage));if(version!=searchVersion||IsDisposed)return;
            }
            count=result.Count;updatingMarks=true;try{grid.Rows.Clear();foreach(var r in result.Rows){var i=grid.Rows.Add(r.HasAttachments?"📎":"",DisplaySender(r.Sender),r.Subject,FormatDate(r.Date),r.Account,r.Folder,marked.Contains(r.Id),r.IsRead?"":"●",r.Favorite?"★":"☆",r.Tags);grid.Rows[i].Tag=r;PaintReadState(grid.Rows[i],r);PaintClientMarks(grid.Rows[i],r);grid.Rows[i].Cells[1].ToolTipText=r.Sender;grid.Rows[i].Cells[2].ToolTipText=r.Account+" / "+r.Folder+" · "+FormatDate(r.Date);}}finally{updatingMarks=false;}UpdateSelectionBar();
            pageLabel.Text=$"{page+1} / {Math.Max(1,(count+149)/150)}";previous.Enabled=page>0;next.Enabled=(page+1)*150<count;
            if(operation==null)status.Text=$"Найдено: {count:N0} писем · {(selectedFolder.HasValue?"Выбранная папка":selectedAccount.HasValue?"Выбранный ящик":"Все ящики")}";
            if(result.Rows.Count==0){current=null;htmlMessageId=0;if(contentTabs.SelectedTab==htmlTab)await htmlView.ShowHtml("<p>Нет выбранного письма</p>");subjectTitle.Text="Здесь будет ваша почта";mailHeader.Text="Добавьте ящик и запустите синхронизацию\r\nили импортируйте письма из файлов.";body.Clear();attachmentPanel.Controls.Clear();originalButton.Visible=false;}
            else await LoadSelected(false);
        }
        catch(Exception ex){ShowError(ex);}
    }
    void ReloadTree()
    {
        string NodeKey(TreeNode node)=>node.Tag switch{Folder f=>"f:"+f.Id,Account a=>"a:"+a.Id,_=>"all"};
        IEnumerable<TreeNode> Descendants(TreeNodeCollection nodes){foreach(TreeNode node in nodes){yield return node;foreach(var child in Descendants(node.Nodes))yield return child;}}
        var expanded=Descendants(tree.Nodes).Where(n=>n.IsExpanded).Select(NodeKey).ToHashSet();var hadTree=tree.Nodes.Count>0;
        loadingTree=true;tree.BeginUpdate();try
        {
            tree.Nodes.Clear();tree.ShowNodeToolTips=true;var all=new TreeNode("Вся почта · входящие"){ToolTipText="Входящие всех ящиков. Общие количества — в скобках; непрочитанные — жирным справа."};tree.Nodes.Add(all);var folders=store.Folders(); TreeNode selection=all;
            foreach(var account in store.Accounts())
            {
                var af=folders.Where(f=>f.AccountId==account.Id).ToList();var root=new TreeNode($"{account.Name}  ({af.Sum(f=>f.Count):N0})"){Tag=account};tree.Nodes.Add(root);if(selectedAccount==account.Id&&!selectedFolder.HasValue)selection=root;
                var nodes=new Dictionary<string,TreeNode>(StringComparer.Ordinal);
                foreach(var folder in af)
                {
                    var parts=string.IsNullOrEmpty(folder.Separator)||folder.Separator=="\0"?new[]{folder.Path}:folder.Path.Split(folder.Separator,StringSplitOptions.None);string key="";var parent=root;
                    foreach(var part in parts) {key+=folder.Separator+part;if(!nodes.TryGetValue(key,out var node)){node=new TreeNode(part){Tag=account};parent.Nodes.Add(node);nodes[key]=node;}parent=node;}
                    parent.Text=(string.IsNullOrEmpty(folder.DisplayName)?parts.Last():folder.DisplayName)+$"  ({folder.Count:N0})";parent.ToolTipText=$"Всего: {folder.Count:N0}. Непрочитанных: {folder.Unread:N0}.";parent.Tag=folder;if(selectedFolder==folder.Id)selection=parent;
                }
                if(!hadTree||expanded.Contains(NodeKey(root)))root.Expand();
                foreach(var node in Descendants(root.Nodes))if(expanded.Contains(NodeKey(node)))node.Expand();
            }
            tree.SelectedNode=selection;selection.EnsureVisible();
        }
        finally{tree.EndUpdate();loadingTree=false;}
    }
    async Task LoadSelected(bool open)
    {
        if(mailMutationInProgress)return;
        if(grid.SelectedRows.Count==0||grid.SelectedRows[0].Tag is not MailRow row)return;
        try
        {
            var detail=await Task.Run(()=>store.Detail(row.Id));if(IsDisposed||grid.SelectedRows.Count==0||(grid.SelectedRows[0].Tag as MailRow)?.Id!=row.Id)return;
            current=detail;originalButton.Visible=store.OriginalMsg(detail.Id)!=null;subjectTitle.Text=detail.Subject;mailHeader.Text=$"От: {detail.Sender}\r\nКому: {detail.Recipients}\r\n{FormatDate(detail.Date)}  ·  {detail.Account} / {detail.Folder}";body.Text=detail.Body;if(contentTabs.SelectedTab==htmlTab)await ShowHtml(detail);
            attachmentPanel.Controls.Clear();foreach(var a in JsonSerializer.Deserialize<List<AttachmentInfo>>(detail.Attachments)??[])
            {var b=Button("↓ "+a.Name);b.Width=200;b.Click+=(_,_)=>{var path=dialogs.Save(this,"attachment",SafeName(a.Name));if(path!=null)Try(()=>store.SaveAttachment(detail,a.Index,path));};attachmentPanel.Controls.Add(b);}SizeAttachments();
            if(open){showingMessage=true;LayoutReader();if(!row.IsRead&&operation==null)await MarkRead(true,false,[row.Id],false);}
        }
        catch(Exception ex){ShowError(ex);}
    }
    bool arrangingReader,layoutInitialized,layoutQueued;
    void ScheduleReaderLayout()
    {
        if(layoutQueued||!IsHandleCreated||IsDisposed||WindowState==FormWindowState.Minimized)return;
        layoutQueued=true;BeginInvoke((Action)(()=>{layoutQueued=false;if(!IsDisposed)LayoutReader();}));
    }
    static void CollapsePanels(SplitContainer split,bool first,bool second)
    {
        split.Panel1MinSize=0;split.Panel2MinSize=0;
        if(first){split.Panel2Collapsed=false;split.Panel1Collapsed=true;}
        else if(second){split.Panel1Collapsed=false;split.Panel2Collapsed=true;}
        else{split.Panel1Collapsed=false;split.Panel2Collapsed=false;}
    }
    static void FitSplitter(SplitContainer split,int desiredFirst,int desiredSecond,int preferred,bool initial)
    {
        if(split.Panel1Collapsed||split.Panel2Collapsed)return;
        var available=split.ClientSize.Width-split.SplitterWidth;if(available<2)return;
        var first=Math.Min(desiredFirst,available/2);var second=Math.Min(desiredSecond,available-first);
        var distance=Math.Clamp(initial||split.SplitterDistance<=0?preferred:split.SplitterDistance,first,available-second);
        // Native SplitContainer can resize to zero while Windows minimizes the form.
        // Keep native minima at zero; apply the usable minima only to this layout pass.
        split.SplitterDistance=distance;
    }
    void LayoutReader()
    {
        if(arrangingReader||!IsHandleCreated||IsDisposed||WindowState==FormWindowState.Minimized||ClientSize.Width<100||outer.ClientSize.Width<2)return;
        arrangingReader=true;outer.SuspendLayout();reader.SuspendLayout();
        try
        {
            var scale=DeviceDpi/96f;narrow=ClientSize.Width/scale<1150;var small=ClientSize.Width/scale<900;foldersButton.Visible=small;
            CollapsePanels(outer,small&&!sideOpen,false);FitSplitter(outer,(int)(150*scale),(int)(320*scale),(int)(240*scale),!layoutInitialized);
            var single=narrow||view.SelectedIndex==1;CollapsePanels(reader,single&&showingMessage,single&&!showingMessage);
            FitSplitter(reader,(int)(430*scale),(int)(300*scale),reader.ClientSize.Width/2,!layoutInitialized);
            filters.Visible=!(narrow&&showingMessage);if(copyButton!=null)copyButton.Visible=reader.Width/scale>440;backButton.Visible=single;
            grid.Columns[0].Visible=true;grid.Columns[3].Visible=ClientSize.Width/scale>750&&(view.SelectedIndex==1||reader.Panel1.ClientSize.Width/scale>520);
            grid.Columns["Tags"]!.Visible=grid.Columns[4].Visible=grid.Columns[5].Visible=view.SelectedIndex==1&&ClientSize.Width/scale>1000;
            grid.Columns[1].Width=Math.Clamp((int)(grid.Width*.30),110,Math.Max(110,(int)(220*scale)));
            SizeAttachments();if(narrow&&!showingMessage)grid.AccessibleDescription="Для просмотра письма нажмите Enter или дважды щёлкните строку.";
            layoutInitialized=true;
        }
        finally{reader.ResumeLayout(true);outer.ResumeLayout(true);arrangingReader=false;}
    }
    void SizeAttachments(){var columns=Math.Max(1,attachmentPanel.Width/208);attachmentPanel.Height=attachmentPanel.Controls.Count==0?0:Math.Min(120,((attachmentPanel.Controls.Count+columns-1)/columns)*46+8);}
    async Task Import()
    {
        var accounts=store.Accounts();if(accounts.Count==0){var id=store.SaveAccount(new(0,"Локальный архив","Локальный","",993,"SSL/TLS","",""));selectedAccount=id;accounts=store.Accounts();ReloadTree();}
        using var chooser=new ImportDialog(accounts,selectedAccount);if(chooser.ShowDialog(this)!=DialogResult.OK)return;var account=chooser.SelectedAccount;selectedAccount=account.Id;selectedFolder=null;
        string[] paths;
        if(chooser.Mode=="folder"){var path=dialogs.ImportFolder(this);if(path==null)return;paths=[path];}
        else {var files=dialogs.ImportFiles(this,chooser.Mode=="pst");if(files==null)return;paths=files;}
        await Job((p,ct)=>chooser.Mode=="pst"?new ImportService(store).Pst(account.Id,paths[0],p,ct):Task.FromResult(new ImportService(store).Files(account.Id,paths,true,p,ct)));
    }
    Task Job(Func<IProgress<JobProgress>,CancellationToken,Task<JobResult>> run)=>RunJob(run,null);
    async Task RunJob(Func<IProgress<JobProgress>,CancellationToken,Task<JobResult>> run,Func<JobResult,string>? describe)
    {
        if(operation!=null)return;operation=new();var ct=operation.Token;syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=deleteAfterSync.Enabled=false;cancelButton.Visible=true;progressBar.Visible=true;paging.Width=500;progressTimer.Start();
        var p=new Progress<JobProgress>(value=>pendingProgress=value);
        string summary;
        try{var result=await Task.Run(()=>run(p,ct),ct);await Task.Run(()=>MailboxFiles.RefreshAll(store,ct,p),ct);summary=describe?.Invoke(result)??$"Готово: новых {result.Added:N0}, уже в архиве {result.Skipped:N0}, ошибок {result.Errors:N0}.";if(result.Errors>0)summary+=" Подробности: Архив\\operations.log";}
        catch(OperationCanceledException){summary="Остановлено. Сохранённые письма остались в архиве; загрузку можно продолжить.";}
        catch(Exception ex){summary="Операция прервана: "+ex.Message;store.Log(summary);dialogs.Message(this,summary);}
        finally{operation.Dispose();operation=null;progressTimer.Stop();pendingProgress=null;progressBar.Visible=false;paging.Width=340;cancelButton.Visible=false;syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=deleteAfterSync.Enabled=true;}
        ReloadTree();await Search();status.Text=summary;store.Log(summary);
    }
    static string SafeName(string value){foreach(var c in Path.GetInvalidFileNameChars())value=value.Replace(c,'_');return string.IsNullOrWhiteSpace(value)?"письмо":value[..Math.Min(value.Length,150)];}
    static string FormatDate(long seconds){try{return DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime.ToString("dd.MM.yyyy HH:mm");}catch{return "—";}}
    static string DisplaySender(string text){if(MimeKit.InternetAddressList.TryParse(text,out var addresses))return string.Join(", ",addresses.Mailboxes.Select(a=>string.IsNullOrWhiteSpace(a.Name)?a.Address:a.Name));return text;}
    MailRow? SelectedMailRow()=>grid.SelectedRows.Count>0?grid.SelectedRows[0].Tag as MailRow:null;
    static string SenderAddress(string text)=>MimeKit.InternetAddressList.TryParse(text,out var parsed)?parsed.Mailboxes.FirstOrDefault()?.Address??text:text;
    void FindSenderAddress(string address)
    {
        search.Clear();subject.Clear();attachments.Checked=false;from.Checked=to.Checked=false;sender.Text=address;exactSenderAddress=address;page=0;showingMessage=false;LayoutReader();QueueSearch();
    }
    SearchFilter CurrentFilter()=>new(selectedAccount,selectedFolder,search.Text,sender.Text,subject.Text,attachments.Checked,from.Checked?from.Value.Date:null,to.Checked?to.Value.Date:null,exactSenderAddress!=null&&sender.Text.Equals(exactSenderAddress,StringComparison.OrdinalIgnoreCase),favoritesOnly,tagFilter,colorFilter,!selectedAccount.HasValue&&!selectedFolder.HasValue);
    long[] ActionIds()=>marked.Count>0?marked.ToArray():grid.SelectedRows.Cast<DataGridViewRow>().Select(r=>r.Tag).OfType<MailRow>().Select(r=>r.Id).Distinct().ToArray();
    void UpdateSelectionBar(){selectionCount.Text=$"Отмечено: {marked.Count:N0}";selectionBar.SuspendLayout();try{foreach(var control in selectionOnly)control.Visible=marked.Count>0;}finally{selectionBar.ResumeLayout(true);}grid.InvalidateColumn(grid.Columns["Marked"]!.Index);}
    void ClearMarks(){selectionVersion++;marked.Clear();if(grid.Columns.Contains("Marked")){updatingMarks=true;try{foreach(DataGridViewRow row in grid.Rows)row.Cells["Marked"].Value=false;}finally{updatingMarks=false;}UpdateSelectionBar();}}
    void MarkPage()
    {
        if(operation!=null)return;selectionVersion++;var rows=grid.Rows.Cast<DataGridViewRow>().Where(r=>r.Tag is MailRow).ToArray();var value=!rows.All(r=>marked.Contains(((MailRow)r.Tag!).Id));updatingMarks=true;
        try{foreach(var row in rows){var id=((MailRow)row.Tag!).Id;if(value)marked.Add(id);else marked.Remove(id);row.Cells["Marked"].Value=value;}}finally{updatingMarks=false;}UpdateSelectionBar();
    }
    async Task MarkAllFound()
    {
        if(operation!=null)return;var filter=CurrentFilter();var version=selectionVersion;try{var ids=await Task.Run(()=>store.MatchingIds(filter));if(IsDisposed||version!=selectionVersion||CurrentFilter()!=filter)return;marked.UnionWith(ids);updatingMarks=true;try{foreach(DataGridViewRow row in grid.Rows)if(row.Tag is MailRow mail)row.Cells["Marked"].Value=marked.Contains(mail.Id);}finally{updatingMarks=false;}UpdateSelectionBar();}catch(Exception ex){ShowError(ex);}
    }
    async Task MoveMarked()
    {
        if(operation!=null)return;var ids=ActionIds();if(ids.Length==0)return;try{var accounts=store.MessageSelection(ids).Select(m=>m.AccountId).Distinct().ToArray();if(accounts.Length!=1){dialogs.Message(this,"Для перемещения выберите письма одного ящика. Удалять в «Удалённые» можно сразу из разных ящиков.");return;}var folder=dialogs.ChooseFolder(this,store,accounts[0]);if(!folder.HasValue){ReloadTree();return;}await MutateMail("move",folder,ids);}catch(Exception ex){ShowError(ex);}
    }
    async Task MutateMail(string action,long? destination=null,long[]? suppliedIds=null)
    {
        if(operation!=null)return;var ids=suppliedIds??ActionIds();if(ids.Length==0)return;
        if(action=="permanent")
        {
            var state=store.MessageSelection(ids);if(state.Any(m=>!m.InTrash)){dialogs.Message(this,"Навсегда удалять можно только письма из папки «Удалённые».");return;}
            if(!dialogs.ConfirmDelete(this,$"Навсегда удалить {state.Count:N0} писем из локального архива?\nВосстановить их через программу будет невозможно."))return;
        }
        operation=new();mailMutationInProgress=true;syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=syncOptionsButton.Enabled=false;mailMenu.Enabled=treeMenu.Enabled=false;int changed=0;
        try
        {
            changed=await Task.Run(()=>action switch{"move"=>store.MoveMessages(ids,destination!.Value),"restore"=>store.RestoreMessages(ids),"permanent"=>store.DeleteMessagesPermanently(ids),_=>store.TrashMessages(ids)});
            await Task.Run(()=>MailboxFiles.RefreshAll(store));ClearMarks();ReloadTree();
        }
        catch(Exception ex){ShowError(ex);}
        finally{mailMutationInProgress=false;operation.Dispose();operation=null;syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=syncOptionsButton.Enabled=true;mailMenu.Enabled=treeMenu.Enabled=true;}
        await Search();status.Text=$"Обработано писем: {changed:N0}. Изменён только локальный архив.";
    }
    void PaintReadState(DataGridViewRow row,MailRow mail)
    {
        row.DefaultCellStyle.Font=mail.IsRead?grid.DefaultCellStyle.Font:unreadFont;
        row.Cells["Unread"].Value=mail.IsRead?"":"●";row.Cells["Unread"].ToolTipText=mail.IsRead?"Прочитано":"Не прочитано";
        row.Cells["Attach"].ToolTipText=mail.HasAttachments?"Есть вложения":"Без вложений";
    }
    void PaintMailCell(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0||e.Graphics==null)return;
        var name=grid.Columns[e.ColumnIndex].Name;
        if(name is not ("Attach" or "Unread")){e.Paint(e.ClipBounds,e.PaintParts&~DataGridViewPaintParts.Focus);e.Handled=true;return;}
        e.Paint(e.ClipBounds,e.PaintParts&~(DataGridViewPaintParts.Focus|DataGridViewPaintParts.ContentForeground));
        if(grid.Rows[e.RowIndex].Tag is MailRow mail)
        {
            var saved=e.Graphics.Save();e.Graphics.SetClip(e.CellBounds);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var scale=DeviceDpi/96f;var cx=e.CellBounds.Left+e.CellBounds.Width/2f;var cy=e.CellBounds.Top+e.CellBounds.Height/2f;
            if(name=="Unread"&&!mail.IsRead){using var brush=new SolidBrush(Palette.Accent);e.Graphics.FillEllipse(brush,cx-3*scale,cy-3*scale,6*scale,6*scale);}
            if(name=="Attach"&&mail.HasAttachments)
            {
                e.Graphics.TranslateTransform(cx,cy);e.Graphics.ScaleTransform(scale*.75f,scale*.75f);e.Graphics.RotateTransform(30);e.Graphics.TranslateTransform(-8,-10);
                using var path=new System.Drawing.Drawing2D.GraphicsPath();path.AddLine(6,14,6,5);path.AddBezier(6,5,6,1,12,1,12,5);path.AddLine(12,5,12,15);path.AddBezier(12,15,12,22,2,22,2,15);path.AddLine(2,15,2,5);path.AddBezier(2,5,2,-3,16,-3,16,5);path.AddLine(16,5,16,15);
                using var pen=new Pen(Palette.Muted,1.6f){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round,LineJoin=System.Drawing.Drawing2D.LineJoin.Round};e.Graphics.DrawPath(pen,path);
            }
            e.Graphics.Restore(saved);
        }
        e.Handled=true;
    }
    async Task MarkRead(bool isRead,bool all=false,long[]? suppliedIds=null,bool refresh=true)
    {
        if(operation!=null)return;var filter=CurrentFilter();if(filter.From>filter.To){status.Text="Дата «С» должна быть раньше даты «По».";return;}var ids=suppliedIds??(all?null:ActionIds());if(ids is {Length:0})return;
        operation=new();readButton.Enabled=unreadButton.Enabled=readAllButton.Enabled=syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=syncOptionsButton.Enabled=false;int changed=0;
        try
        {
            changed=await Task.Run(()=>store.SetReadState(ids??store.MatchingIds(filter),isRead));
            await Task.Run(()=>MailboxFiles.RefreshReadStates(store));
            if(!refresh&&ids!=null)foreach(DataGridViewRow row in grid.Rows)if(row.Tag is MailRow mail&&ids.Contains(mail.Id)){var updated=mail with{IsRead=isRead};row.Tag=updated;PaintReadState(row,updated);}
        }
        catch(Exception ex){ShowError(ex);}
        finally{operation.Dispose();operation=null;readButton.Enabled=unreadButton.Enabled=readAllButton.Enabled=syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=syncOptionsButton.Enabled=true;}
        ReloadTree();if(refresh)await Search();status.Text=$"{(isRead?"Помечено прочитанными":"Помечено непрочитанными")}: {changed:N0}.";
    }
    void Try(Action action){try{action();}catch(Exception ex){ShowError(ex);}}
    void ShowError(Exception ex){dialogs.Message(this,ex.Message);}
    internal void PreviewLayout(int width,int height,bool compact,bool open=false)
    {
        ClientSize=new(width,height);view.SelectedIndex=compact?1:0;showingMessage=open;LayoutReader();PerformLayout();
    }
    internal void CheckTreePainting(string destination)
    {
        if(tree.Nodes.Count<2)throw new Exception("Tree fixture needs two mailbox nodes.");
        var selected=tree.SelectedNode;tree.SelectedNode=tree.Nodes[1];tree.Invalidate();tree.Update();
        byte[] Capture(){using var image=new Bitmap(tree.Width,tree.Height);tree.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));using var data=new MemoryStream();image.Save(data,System.Drawing.Imaging.ImageFormat.Png);return data.ToArray();}
        var baseline=Capture();
        for(int i=0;i<30;i++){foreach(TreeNode node in tree.Nodes){tree.HoverForCheck(new Point(60,node.Bounds.Y+tree.ItemHeight/2));}tree.LeaveForCheck();}
        if(!baseline.SequenceEqual(Capture()))throw new Exception("Tree hover repaint leaves artifacts.");
        for(int i=0;i<15;i++){tree.SelectedNode=tree.Nodes[0];tree.Update();tree.SelectedNode=tree.Nodes[1];tree.Update();}
        if(!baseline.SequenceEqual(Capture()))throw new Exception("Tree selection repaint leaves artifacts.");
        using(var image=new Bitmap(tree.Width,tree.Height)){tree.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(destination,"mailbox-tree.png"));}
        tree.SelectedNode=selected;
    }
    internal Task CheckModeMenu()=>view.CheckMenuLifecycle();
    async Task RenameSelected()
    {
        if(operation!=null)return;
        try
        {
            if(tree.SelectedNode?.Tag is Account account){var name=dialogs.Rename(this,"Переименовать ящик",account.Name);if(!string.IsNullOrWhiteSpace(name))store.SaveAccount(account with{Name=name.Trim()});}
            else if(tree.SelectedNode?.Tag is Folder folder){var oldName=string.IsNullOrEmpty(folder.DisplayName)?folder.Path.Split(folder.Separator,StringSplitOptions.None).Last():folder.DisplayName;var name=dialogs.Rename(this,"Переименовать папку в архиве",oldName);if(name!=null)store.RenameFolder(folder.Id,name);}
            await Task.Run(()=>MailboxFiles.RefreshAll(store));ReloadTree();await Search();
        }catch(Exception ex){ShowError(ex);}
    }
    async Task DeleteSelected()
    {
        if(operation!=null)return;var tag=tree.SelectedNode?.Tag;if(tag is not (Account or Folder))return;
        try
        {
            var folder=tag as Folder;var account=tag as Account;var count=folder!=null?store.Subtree(folder).Sum(f=>f.Count):store.Folders().Where(f=>f.AccountId==account!.Id).Sum(f=>f.Count);
            var name=account?.Name??folder!.DisplayName;if(string.IsNullOrEmpty(name))name=folder!.Path;
            if(!dialogs.ConfirmDelete(this,$"Удалить «{name}» и вложенные папки из локального архива?\nПисем: {count:N0}. Локальные копии будут удалены без возможности отмены.\n\nПочта на сервере не изменится. При следующей синхронизации удалённая локальная папка может загрузиться снова."))return;
            operation=new();syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=false;treeMenu.Enabled=false;status.Text="Удаление локальных копий…";
            try{await Task.Run(()=>store.DeleteLocal(account?.Id,folder));}
            finally{operation.Dispose();operation=null;syncButton.Enabled=importButton.Enabled=addButton.Enabled=editButton.Enabled=manageButton.Enabled=true;treeMenu.Enabled=true;}
            await Task.Run(()=>MailboxFiles.RefreshAll(store));selectedFolder=null;selectedAccount=folder?.AccountId;ReloadTree();await Search();
        }catch(Exception ex){ShowError(ex);}
    }
    sealed record ViewState(int Mode,long? Account);
}
