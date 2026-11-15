namespace MailArchive;

public sealed class InputFrame : UserControl
{
    readonly Control input;
    public InputFrame(Control control)
    {
        input=control;input.Dock=DockStyle.None;Height=38;BackColor=Color.White;Controls.Add(input);SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);input.Font=new("Segoe UI",9.5f);
    }
    protected override void OnResize(EventArgs e){base.OnResize(e);if(input!=null){var h=Math.Min(Height-10,input.PreferredSize.Height);input.SetBounds(9,Math.Max(1,(Height-h)/2),Math.Max(20,Width-18),h);}}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using var path=Palette.Round(new RectangleF(1,1,Width-3,Height-3),8);using var pen=new Pen(Palette.Line);e.Graphics.DrawPath(pen,path);}
}
