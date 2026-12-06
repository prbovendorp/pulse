using System.Drawing.Drawing2D;

namespace Pulso.App;

internal static class PulseDrawing
{
    public static readonly Color Cyan = Color.FromArgb(91, 220, 255);
    public static readonly Color Magenta = Color.FromArgb(238, 76, 206);

    public static GraphicsPath Rounded(RectangleF bounds, float radius)
    {
        GraphicsPath path = new();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Cardiogram(Graphics graphics, RectangleF bounds, float stroke = 2)
    {
        using Pen pen = new(Cyan, stroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        float middle = bounds.Top + bounds.Height / 2;
        float pulseLeft = bounds.Left + bounds.Width * 0.40f;
        float pulseWidth = Math.Min(38, bounds.Width * 0.25f);
        PointF[] points =
        [
            new(bounds.Left, middle),
            new(pulseLeft, middle),
            new(pulseLeft + pulseWidth * 0.3f, bounds.Top),
            new(pulseLeft + pulseWidth * 0.65f, bounds.Bottom),
            new(pulseLeft + pulseWidth, middle),
            new(bounds.Right, middle)
        ];
        graphics.DrawLines(pen, points);
    }
}
