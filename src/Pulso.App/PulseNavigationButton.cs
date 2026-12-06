using System.Drawing.Drawing2D;

namespace Pulso.App;

internal sealed class PulseNavigationButton(int section) : Button
{
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath shape = PulseDrawing.Rounded(new RectangleF(1, 1, Width - 2, Height - 2), 8);
        using SolidBrush fill = new(BackColor);
        e.Graphics.FillPath(fill, shape);
        if (Tag as string == "selected")
        {
            using Pen selected = new(SystemInformation.HighContrast ? ForeColor : PulseDrawing.Cyan, 3);
            e.Graphics.DrawLine(selected, 2, 10, 2, Height - 10);
        }
        using Pen icon = new(ForeColor, 1.4f);
        float middle = Height / 2f;
        if (section == 0)
        {
            e.Graphics.DrawRectangle(icon, 11, middle - 9, 21, 15);
            e.Graphics.DrawLine(icon, 21, middle + 7, 21, middle + 11);
            e.Graphics.DrawLine(icon, 16, middle + 11, 26, middle + 11);
        }
        else if (section == 1)
        {
            e.Graphics.DrawRectangle(icon, 13, middle - 8, 17, 17);
            for (int pin = 0; pin < 3; pin++)
            {
                float offset = 16 + pin * 5;
                e.Graphics.DrawLine(icon, offset, middle - 12, offset, middle - 8);
                e.Graphics.DrawLine(icon, offset, middle + 9, offset, middle + 13);
            }
        }
        else
        {
            e.Graphics.DrawEllipse(icon, 12, middle - 10, 20, 20);
            e.Graphics.DrawEllipse(icon, 18, middle - 4, 8, 8);
        }
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(40, 0, Width - 44, Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5));
        }
    }
}
