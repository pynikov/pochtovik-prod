namespace MailArchive;

public sealed class NameDialog:AppForm
{
    readonly FieldBox field=new(){Dock=DockStyle.Top};
    public string Value=>this.field.Text.Trim();
    public NameDialog(string caption,string value,string? fieldLabel=null,bool allowEmpty=false)
    {
        Text=caption;ClientSize=new(440,180);MinimumSize=new(380,220);AutoScaleMode=AutoScaleMode.Dpi;Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;StartPosition=FormStartPosition.CenterParent;MaximizeBox=MinimizeBox=false;
        var isTag=caption.Contains("тег",StringComparison.OrdinalIgnoreCase);allowEmpty|=isTag;fieldLabel??=isTag?(caption.Contains("Показать",StringComparison.OrdinalIgnoreCase)?"Тег для фильтра (пусто — все письма)":"Теги через запятую (пусто — убрать теги)"):"Название";
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new(20),ColumnCount=1};Controls.Add(layout);layout.Controls.Add(new Label{Text=fieldLabel,AutoSize=true,ForeColor=Palette.Muted});layout.Controls.Add(field);field.Text=value;
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.RightToLeft};var ok=new RoundedButton{Text="Сохранить",Primary=true};var cancel=new RoundedButton{Text="Отмена",DialogResult=DialogResult.Cancel,CausesValidation=false};buttons.Controls.Add(ok);buttons.Controls.Add(cancel);layout.Controls.Add(buttons);AcceptButton=ok;CancelButton=cancel;
        ok.Click+=(_,_)=>{if(allowEmpty||Value.Length>0)DialogResult=DialogResult.OK;};
    }
}
