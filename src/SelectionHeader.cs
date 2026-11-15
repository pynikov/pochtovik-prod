using System.Windows.Forms.VisualStyles;
namespace MailArchive;
public sealed class SelectionHeader:DataGridViewColumnHeaderCell
{
    protected override void Paint(Graphics graphics,Rectangle clipBounds,Rectangle cellBounds,int rowIndex,DataGridViewElementStates dataGridViewElementState,object? value,object? formattedValue,string? errorText,DataGridViewCellStyle cellStyle,DataGridViewAdvancedBorderStyle advancedBorderStyle,DataGridViewPaintParts paintParts)
    {
        base.Paint(graphics,clipBounds,cellBounds,rowIndex,dataGridViewElementState,null,null,errorText,cellStyle,advancedBorderStyle,paintParts&~DataGridViewPaintParts.ContentForeground);
        var values=DataGridView?.Rows.Cast<DataGridViewRow>().Select(r=>r.Cells[ColumnIndex].Value is true).ToArray()??[];var state=values.Length>0&&values.All(x=>x)?CheckBoxState.CheckedNormal:values.Any(x=>x)?CheckBoxState.MixedNormal:CheckBoxState.UncheckedNormal;var size=CheckBoxRenderer.GetGlyphSize(graphics,state);CheckBoxRenderer.DrawCheckBox(graphics,new Point(cellBounds.X+(cellBounds.Width-size.Width)/2,cellBounds.Y+(cellBounds.Height-size.Height)/2),state);
    }
}
