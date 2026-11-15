namespace MailArchive;

public sealed class FolderDialog:AppForm
{
    readonly ArchiveStore store;readonly long account;readonly ComboBox folders=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public long FolderId=>(folders.SelectedItem as Choice)?.Folder.Id??0;
    sealed record Choice(Folder Folder,string Label){public override string ToString()=>Label;}
    public FolderDialog(ArchiveStore store,long account)
    {
        this.store=store;this.account=account;Text="Перемещение писем — "+store.Accounts().Single(a=>a.Id==account).Name;Font=new("Segoe UI",9.5f);AutoScaleMode=AutoScaleMode.Dpi;BackColor=Palette.Canvas;ClientSize=new(520,270);MinimumSize=new(450,300);StartPosition=FormStartPosition.CenterParent;MaximizeBox=MinimizeBox=false;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new(22),ColumnCount=1};Controls.Add(layout);layout.Controls.Add(new Label{Text="Ящик: "+store.Accounts().Single(a=>a.Id==account).Name,AutoSize=true,ForeColor=Palette.Ink});layout.Controls.Add(new Label{Text="Папка назначения в локальном архиве",AutoSize=true,ForeColor=Palette.Muted});layout.Controls.Add(new InputFrame(folders){Dock=DockStyle.Top});
        var create=new RoundedButton{Text="Новая папка",Width=150};layout.Controls.Add(create);var note=new Label{Text="Серверная почта не изменяется. Привязка оригиналов к ящику сохраняется.",AutoSize=true,MaximumSize=new(460,0),ForeColor=Palette.Muted};layout.Controls.Add(note);
        var buttons=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,FlowDirection=FlowDirection.RightToLeft};var ok=new RoundedButton{Text="Переместить",Primary=true};var cancel=new RoundedButton{Text="Отмена",DialogResult=DialogResult.Cancel,CausesValidation=false};buttons.Controls.AddRange([ok,cancel]);layout.Controls.Add(buttons);AcceptButton=ok;CancelButton=cancel;
        create.Click+=(_,_)=>{using var name=new NameDialog("Новая локальная папка","");if(name.ShowDialog(this)!=DialogResult.OK)return;try{var selected=(folders.SelectedItem as Choice)?.Folder;var id=store.CreateLocalFolder(account,name.Value,selected is {IsLocal:true}&&selected.Path!="@local/trash"?selected.Id:null);Reload(id);}catch(Exception ex){MessageBox.Show(this,ex.Message,AppBrand.Title("Ошибка"),MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
        ok.Click+=(_,_)=>{if(FolderId>0)DialogResult=DialogResult.OK;};Reload(null);
    }
    void Reload(long? selected)
    {
        var all=store.Folders().Where(f=>f.AccountId==account).ToList();var names=all.ToDictionary(f=>f.Path,f=>f.DisplayName);string Label(Folder f){if(string.IsNullOrEmpty(f.Separator)||f.Separator=="\0")return string.IsNullOrEmpty(f.DisplayName)?f.Path:f.DisplayName;var result=new List<string>();var prefix="";foreach(var part in f.Path.Split(f.Separator)){prefix=prefix.Length==0?part:prefix+f.Separator+part;result.Add(names.TryGetValue(prefix,out var value)&&!string.IsNullOrEmpty(value)?value:part);}return string.Join(" / ",result);}
        folders.DataSource=all.Select(f=>new Choice(f,Label(f))).OrderBy(f=>f.Label,StringComparer.CurrentCultureIgnoreCase).ToList();if(selected.HasValue)folders.SelectedItem=folders.Items.Cast<Choice>().FirstOrDefault(c=>c.Folder.Id==selected);
    }
}
