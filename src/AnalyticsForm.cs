using System.Drawing.Drawing2D;

namespace MailArchive;

public sealed class AnalyticsForm:AppForm
{
    readonly ArchiveStore store;readonly ComboBox book=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=230},period=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
    readonly DateTimePicker from=new(){Width=130,Format=DateTimePickerFormat.Short},to=new(){Width=130,Format=DateTimePickerFormat.Short};
    readonly Label totals=new(){Dock=DockStyle.Top,Height=84,Padding=new(22,16,12,0),Font=new("Segoe UI Semibold",15),ForeColor=Palette.Ink};
    readonly MailChart chart=new(){Dock=DockStyle.Fill};readonly ListView leaders=new(){Dock=DockStyle.Right,Width=325,View=View.Details,FullRowSelect=true,BorderStyle=BorderStyle.None};int version;
    public AnalyticsForm(ArchiveStore store,long? selected)
    {
        this.store=store;Text="Аналитика почтового архива";Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;ClientSize=new(1150,700);MinimumSize=new(850,550);StartPosition=FormStartPosition.CenterParent;
        book.Items.Add(new BookChoice(null,"Все ящики"));foreach(var a in store.Accounts())book.Items.Add(new BookChoice(a.Id,a.Name));book.SelectedItem=book.Items.Cast<BookChoice>().FirstOrDefault(b=>b.Id==selected)??book.Items[0];period.Items.AddRange(["Месяцы","Кварталы","Годы"]);period.SelectedIndex=0;from.Value=new(DateTime.Today.Year,1,1);to.Value=DateTime.Today;
        var toolbar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new(18),WrapContents=true};toolbar.Controls.AddRange([book,period,new Label{Text="С",AutoSize=true,Margin=new(7,7,2,0)},from,new Label{Text="По",AutoSize=true,Margin=new(7,7,2,0)},to]);var export=new RoundedButton{Text="Экспорт CSV"};toolbar.Controls.Add(export);
        var center=new Panel{Dock=DockStyle.Fill,Padding=new(18,8,18,16)};center.Controls.Add(chart);center.Controls.Add(leaders);leaders.Columns.Add("Отправитель",240);leaders.Columns.Add("Писем",65);var note=new Label{Dock=DockStyle.Bottom,Height=38,Padding=new(20,8,0,0),ForeColor=Palette.Muted,Text="По дате писем в локальном архиве. Столбцы: всего писем и с вложениями. Без внешней аналитики и передачи данных."};Controls.Add(center);Controls.Add(totals);Controls.Add(toolbar);Controls.Add(note);
        foreach(var box in new[]{book,period})box.SelectedIndexChanged+=async(_,_)=>await Reload();from.ValueChanged+=async(_,_)=>await Reload();to.ValueChanged+=async(_,_)=>await Reload();Shown+=async(_,_)=>await Reload();
        export.Click+=(_,_)=>{if(chart.Data==null)return;using var dialog=new SaveFileDialog{Title=AppBrand.Title("Экспорт аналитики"),Filter="CSV|*.csv",FileName="Почтовая аналитика.csv"};if(dialog.ShowDialog(this)!=DialogResult.OK)return;File.WriteAllLines(dialog.FileName,new[]{"Период;Всего;С вложениями"}.Concat(chart.Data.Periods.Select(p=>$"{p.Period};{p.Total};{p.Attachments}")),new System.Text.UTF8Encoding(true));};
    }
    async Task Reload()
    {
        if(book.SelectedItem is not BookChoice b||from.Value.Date>to.Value.Date){totals.Text="Проверьте период дат.";return;}Text="Аналитика — "+b.Label;var v=++version;var account=b.Id;var start=from.Value.Date;var end=to.Value.Date;var grouping=period.Text;
        try{var data=await Task.Run(()=>store.Analytics(account,start,end,grouping));if(IsDisposed||v!=version)return;totals.Text=$"Писем  {data.Total:N0}     Непрочитано  {data.Unread:N0}     ★  {data.Favorites:N0}     С вложениями  {data.Attachments:N0}";chart.Data=data;chart.Invalidate();leaders.Items.Clear();foreach(var sender in data.Senders)leaders.Items.Add(new ListViewItem([sender.Key,sender.Value.ToString("N0")]));}catch(Exception ex){totals.Text="Не удалось построить аналитику: "+ex.Message;}
    }
}

public sealed class MailChart:Control
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public AnalyticsResult? Data {get;set;}
    public MailChart(){DoubleBuffered=true;BackColor=Color.White;Font=new("Segoe UI",9);ResizeRedraw=true;}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var data=Data?.Periods;
        using var text=new SolidBrush(Palette.Muted);using var titleFont=new Font(Font,FontStyle.Bold);e.Graphics.DrawString("ДИНАМИКА ПОЧТЫ",titleFont,text,20,16);
        if(data==null||data.Count==0){e.Graphics.DrawString("В выбранном периоде писем нет",Font,text,24,80);return;}
        var shown=data.Count>36?data.TakeLast(36).ToList():data;var area=new RectangleF(58,65,Math.Max(40,Width-88),Math.Max(50,Height-145));var max=Math.Max(1,shown.Max(p=>p.Total));using var line=new Pen(Palette.Line);using var blue=new SolidBrush(Palette.Accent);using var teal=new SolidBrush(Color.FromArgb(53,181,166));
        for(int i=0;i<=4;i++){float y=area.Bottom-area.Height*i/4;e.Graphics.DrawLine(line,area.Left,y,area.Right,y);e.Graphics.DrawString((max*i/4).ToString("N0"),Font,text,4,y-7);}
        float step=area.Width/shown.Count,bar=Math.Min(38,step*.52f);for(int i=0;i<shown.Count;i++)
        {
            var p=shown[i];var x=area.Left+i*step+(step-bar)/2;var height=(float)p.Total/max*area.Height;var rect=new RectangleF(x,area.Bottom-height,bar,Math.Max(1,height));using var path=Palette.Round(rect,Math.Min(5,Math.Max(1,rect.Height/2)));e.Graphics.FillPath(blue,path);
            var attached=(float)p.Attachments/max*area.Height;if(attached>0)e.Graphics.FillRectangle(teal,x,area.Bottom-attached,bar,attached);
            if(shown.Count<=14||i%Math.Max(1,shown.Count/8)==0){var label=p.Period;var state=e.Graphics.Save();e.Graphics.TranslateTransform(x,area.Bottom+8);e.Graphics.RotateTransform(-25);e.Graphics.DrawString(label,Font,text,0,0);e.Graphics.Restore(state);}
        }
        e.Graphics.FillRectangle(blue,20,Height-28,12,12);e.Graphics.DrawString("Всего",Font,text,39,Height-30);e.Graphics.FillRectangle(teal,110,Height-28,12,12);e.Graphics.DrawString("С вложениями",Font,text,129,Height-30);
    }
}
