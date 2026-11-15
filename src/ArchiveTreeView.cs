namespace MailArchive;

public sealed class ArchiveTreeView : TreeView
{
    TreeNode? hovered;
    public ArchiveTreeView()
    {
        DrawMode=TreeViewDrawMode.OwnerDrawAll;
        HotTracking=false;
        ShowNodeToolTips=false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);var node=GetNodeAt(e.Location);
        if(node==hovered)return;
        InvalidateRow(hovered);hovered=node;InvalidateRow(hovered);
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);InvalidateRow(hovered);hovered=null;}
    protected override void OnAfterSelect(TreeViewEventArgs e){base.OnAfterSelect(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    void InvalidateRow(TreeNode? node){if(node!=null)Invalidate(new Rectangle(0,node.Bounds.Top,ClientSize.Width,ItemHeight));}
    internal void RepaintRowForCheck(TreeNode node){InvalidateRow(node);Update();}
    internal void HoverForCheck(Point point){OnMouseMove(new MouseEventArgs(MouseButtons.None,0,point.X,point.Y,0));Update();}
    internal void LeaveForCheck(){OnMouseLeave(EventArgs.Empty);Update();}
}
