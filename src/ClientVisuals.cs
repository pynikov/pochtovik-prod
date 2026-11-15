namespace MailArchive;

internal static class ClientVisuals
{
    public static void Grid(DataGridView grid)
    {
        grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.GridColor=Palette.Line;grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersHeight=36;grid.ColumnHeadersDefaultCellStyle.BackColor=Color.White;grid.ColumnHeadersDefaultCellStyle.ForeColor=Palette.Muted;grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Color.White;grid.RowTemplate.Height=31;grid.DefaultCellStyle.SelectionBackColor=Palette.Selected;grid.DefaultCellStyle.SelectionForeColor=Palette.Ink;grid.DefaultCellStyle.ForeColor=Palette.Ink;grid.DefaultCellStyle.Padding=new(6,2,6,2);grid.BackgroundColor=Color.White;
    }
}
