namespace Pulso.App;

internal sealed class ThemedComboBox : ComboBox
{
    public ThemedComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        ItemHeight = Font.Height + 4;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        bool highlighted = (e.State & DrawItemState.Selected) != 0 &&
            (e.State & DrawItemState.ComboBoxEdit) == 0;
        using SolidBrush background = new(highlighted ? SystemColors.Highlight : BackColor);
        e.Graphics.FillRectangle(background, e.Bounds);
        string label = e.Index >= 0 ? GetItemText(Items[e.Index]) ?? "" : Text;
        TextRenderer.DrawText(e.Graphics, label, Font, e.Bounds,
            highlighted ? SystemColors.HighlightText : ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        e.DrawFocusRectangle();
        base.OnDrawItem(e);
    }
}
