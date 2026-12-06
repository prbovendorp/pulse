using System.Drawing.Drawing2D;

namespace Pulso.App;

internal sealed class PulseToggle : CheckBox
{
    public PulseToggle()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        AutoSize = true;
        MinimumSize = new Size(80, 30);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size text = TextRenderer.MeasureText(Text, Font);
        return new Size(text.Width + 60, Math.Max(30, text.Height + 8));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color active = SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(0, 167, 211);
        RectangleF track = new(Width - 46, (Height - 22) / 2f, 42, 22);
        using GraphicsPath outline = PulseDrawing.Rounded(track, 11);
        using SolidBrush background = new(Checked ? active : Color.FromArgb(104, 121, 139));
        e.Graphics.FillPath(background, outline);
        using SolidBrush knob = new(Color.White);
        e.Graphics.FillEllipse(knob, track.Left + (Checked ? 22 : 3), track.Top + 3, 16, 16);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width - 54, Height),
            Enabled ? ForeColor : SystemColors.GrayText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
        }
    }
}
