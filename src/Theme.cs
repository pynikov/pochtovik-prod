using System.Drawing.Drawing2D;

namespace MailArchive;

internal static class Palette
{
    public static readonly Color Ink=Color.FromArgb(31,41,59),Muted=Color.FromArgb(113,126,147),Accent=Color.FromArgb(76,101,232),Canvas=Color.FromArgb(245,247,251),Line=Color.FromArgb(225,230,239),Selected=Color.FromArgb(231,237,255);
    public static GraphicsPath Round(RectangleF r,float radius)
    {
        var p=new GraphicsPath();var d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
}

public class RoundedButton : Control, IButtonControl
{
    bool hover,pressed;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Primary {get;set;}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected {get;set;}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public DialogResult DialogResult {get;set;}
    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable|ControlStyles.StandardClick,true);
        SetStyle(ControlStyles.StandardDoubleClick,false);
        AutoSize=false;TabStop=true;AccessibleRole=AccessibleRole.PushButton;Size=new(128,38);Margin=new(0,0,8,8);Cursor=Cursors.Hand;Font=new("Segoe UI",9.5f);BackColor=Palette.Canvas;ForeColor=Palette.Ink;
    }
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();pressed=true;}Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Parent?.BackColor??Palette.Canvas);}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){pressed=false;base.OnLostFocus(e);Invalidate();}
    protected override void OnEnabledChanged(EventArgs e){hover=pressed=false;base.OnEnabledChanged(e);Invalidate();}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space){pressed=true;e.Handled=true;Invalidate();}base.OnKeyDown(e);}
    protected override void OnKeyUp(KeyEventArgs e){if(e.KeyCode==Keys.Space){pressed=false;e.Handled=true;PerformClick();Invalidate();}base.OnKeyUp(e);}
    public void NotifyDefault(bool value){Invalidate();}
    public void PerformClick(){if(!Enabled||!Visible)return;OnClick(EventArgs.Empty);}
    protected override void OnClick(EventArgs e)
    {
        if(!Enabled)return;
        base.OnClick(e);
        if(!IsDisposed&&DialogResult!=DialogResult.None&&FindForm() is {} form)form.DialogResult=DialogResult;
    }
    protected override bool ProcessDialogKey(Keys keyData){if(keyData==Keys.Enter){PerformClick();return true;}return base.ProcessDialogKey(keyData);}
    protected override AccessibleObject CreateAccessibilityInstance()=>new ButtonAccessibility(this);
    sealed class ButtonAccessibility(RoundedButton owner):ControlAccessibleObject(owner)
    {public override string? DefaultAction=>"Нажать";public override void DoDefaultAction()=>owner.PerformClick();}
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor??Palette.Canvas);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var fill=Primary?Palette.Accent:Selected?Palette.Selected:Color.FromArgb(232,237,246);
        if(hover)fill=Primary?Color.FromArgb(61,83,207):Color.FromArgb(219,227,243);if(pressed)fill=Primary?Color.FromArgb(50,72,190):Color.FromArgb(205,216,238);if(!Enabled)fill=Color.FromArgb(237,240,246);
        using var path=Palette.Round(new RectangleF(1,1,Width-2,Height-2),6*DeviceDpi/96f);using var brush=new SolidBrush(fill);
        e.Graphics.FillPath(brush,path);var textColor=!Enabled?Color.FromArgb(153,164,183):Primary?Color.White:Selected?Palette.Accent:Palette.Ink;
        TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(9,0,Width-18,Height),textColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
        if(Focused&&ShowFocusCues){using var pen=new Pen(textColor,1);e.Graphics.DrawLine(pen,Width/2-12,Height-7,Width/2+12,Height-7);}
    }
    internal void PreviewInteraction(bool over,bool down){hover=over;pressed=down;Invalidate();}
}

public sealed class FieldBox : UserControl
{
    readonly TextBox input=new(){BorderStyle=BorderStyle.None,BackColor=Color.White};
    readonly Label placeholder=new(){AutoSize=false,BackColor=Color.White,ForeColor=Palette.Muted,TextAlign=ContentAlignment.MiddleLeft,Cursor=Cursors.IBeam};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string PlaceholderText {get=>placeholder.Text;set{placeholder.Text=value;AccessibleName=value;input.AccessibleName=value;}}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool UseSystemPasswordChar{get=>input.UseSystemPasswordChar;set=>input.UseSystemPasswordChar=value;}
    [System.Diagnostics.CodeAnalysis.AllowNull]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public override string Text {get=>input?.Text??"";set{if(input!=null)input.Text=value??"";}}
    public FieldBox()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
        Size=new(200,38);Margin=new(0,0,8,8);BackColor=Color.White;Font=new("Segoe UI",9.5f);input.Font=Font;input.ForeColor=Palette.Ink;Controls.Add(input);Controls.Add(placeholder);placeholder.Font=Font;
        void UpdateHint(){placeholder.Visible=input.Text.Length==0&&!input.Focused;placeholder.BringToFront();Invalidate();}
        input.TextChanged+=(_,_)=>{UpdateHint();OnTextChanged(EventArgs.Empty);};input.GotFocus+=(_,_)=>UpdateHint();input.LostFocus+=(_,_)=>UpdateHint();Click+=(_,_)=>input.Focus();placeholder.Click+=(_,_)=>input.Focus();
    }
    public void Clear()=>input.Clear();
    protected override void OnResize(EventArgs e){base.OnResize(e);if(input!=null){var pad=(int)(12*DeviceDpi/96f);input.SetBounds(pad,Math.Max(2,(Height-input.PreferredHeight)/2),Math.Max(10,Width-pad*2),input.PreferredHeight);if(placeholder!=null)placeholder.Bounds=input.Bounds;}}
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);if(input!=null)input.Font=Font;}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),8*DeviceDpi/96f);using var pen=new Pen(input.Focused?Palette.Accent:Palette.Line);e.Graphics.DrawPath(pen,path);}
}

public sealed class ModePicker : RoundedButton
{
    readonly ContextMenuStrip menu=new(){ShowImageMargin=false,BackColor=Color.White,ForeColor=Palette.Ink,Padding=new(5)};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public List<object> Items {get;}=[];
    int selectedIndex=-1;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex {get=>selectedIndex;set{if(selectedIndex==value)return;selectedIndex=value;Text=(value>=0&&value<Items.Count?Items[value].ToString():"")+"  ▾";SelectedIndexChanged?.Invoke(this,EventArgs.Empty);Invalidate();}}
    public event EventHandler? SelectedIndexChanged;
    public ModePicker(){Width=190;AccessibleName="Вид списка";AccessibleRole=AccessibleRole.ComboBox;}
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);if(IsDisposed||Disposing)return;
        if(menu.Visible){menu.Close();return;}
        PrepareMenu();menu.Show(this,new Point(0,Height+3));
    }
    void PrepareMenu()
    {
        menu.Font=Font;
        if(menu.Items.Count!=Items.Count)
        {
            var previous=menu.Items.Cast<ToolStripItem>().ToArray();menu.Items.Clear();foreach(var old in previous)old.Dispose();
            for(var i=0;i<Items.Count;i++){var index=i;var item=new ToolStripMenuItem(Items[i].ToString()){Padding=new(8,7,8,7)};item.Click+=(_,_)=>SelectedIndex=index;menu.Items.Add(item);}
        }
        for(int i=0;i<menu.Items.Count;i++)((ToolStripMenuItem)menu.Items[i]).Checked=i==SelectedIndex;
    }
    protected override void Dispose(bool disposing){if(disposing)menu.Dispose();base.Dispose(disposing);}
    internal async Task CheckMenuLifecycle()
    {
        menu.Opacity=0;
        try
        {
            for(int i=0;i<20;i++)
            {
                OnClick(EventArgs.Empty);await Task.Delay(10);
                if(i%2==0)((ToolStripMenuItem)menu.Items[i%Items.Count]).PerformClick();
                menu.Close();await Task.Delay(10);
                if(menu.IsDisposed)throw new Exception("Mode menu was disposed while processing its close event.");
            }
        }
        finally{menu.Close();menu.Opacity=1;}
    }
}

public sealed class AttachmentFilter : RoundedButton
{
    bool isChecked;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Checked {get=>isChecked;set{if(isChecked==value)return;isChecked=value;Selected=value;Text=value?"✓  С вложениями":"С вложениями";Invalidate();CheckedChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? CheckedChanged;
    public AttachmentFilter(){Text="С вложениями";Width=138;AccessibleRole=AccessibleRole.CheckButton;}
    protected override void OnClick(EventArgs e){Checked=!Checked;base.OnClick(e);}
}

public sealed class DateField : UserControl
{
    readonly DateTimePicker input=new(){Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",ShowCheckBox=true,Checked=false};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public DateTime Value{get=>input.Value;set=>input.Value=value;}
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Checked{get=>input.Checked;set=>input.Checked=value;}
    public event EventHandler? ValueChanged;
    public DateField()
    {
        Size=new(142,38);Margin=new(0,0,8,8);BackColor=Color.White;Font=new("Segoe UI",9.5f);input.Font=Font;Controls.Add(input);input.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
    }
    protected override void OnResize(EventArgs e){base.OnResize(e);if(input!=null)input.SetBounds(8,Math.Max(2,(Height-input.PreferredHeight)/2),Math.Max(50,Width-16),input.PreferredHeight);}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),8*DeviceDpi/96f);using var pen=new Pen(Palette.Line);e.Graphics.DrawPath(pen,path);}
}
