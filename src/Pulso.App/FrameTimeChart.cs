using Pulso.Contracts;

namespace Pulso.App;

internal sealed record FrameTimeChartGeometry(RectangleF Bounds, RectangleF Plot, double Maximum, float Scale);

internal static class FrameTimeChart
{
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public static FrameTimeChartGeometry Draw(Graphics graphics, RectangleF bounds, Font font,
        FrameTimePoint[]? samples, float scale, bool drawCurve = true)
    {
        FrameTimePoint[] points = (samples ?? [])
            .Where(point => double.IsFinite(point.AgeSeconds) && point.AgeSeconds is >= 0 and <= 10 &&
                double.IsFinite(point.Milliseconds) && point.Milliseconds > 0)
            .OrderByDescending(point => point.AgeSeconds).ToArray();
        using SolidBrush text = new(Color.FromArgb(240, 244, 249));
        using SolidBrush muted = new(Color.FromArgb(176, 189, 206));
        using Font small = new(font.FontFamily, font.Size * 0.76f, FontStyle.Regular, GraphicsUnit.Point);
        using Pen grid = new(Color.FromArgb(65, 167, 190, 214), Math.Max(1, scale));
        graphics.DrawLine(grid, bounds.Left, bounds.Top, bounds.Right, bounds.Top);
        float headerY = bounds.Top + 8 * scale;
        graphics.DrawString("Frametime", small, text, bounds.Left, headerY);
        string current = points.Length > 0 ? $"{points[^1].Milliseconds:0.0} ms" : "— ms";
        SizeF currentSize = graphics.MeasureString(current, small);
        graphics.DrawString(current, small, text, bounds.Right - currentSize.Width, headerY);

        double largest = points.Length > 0 ? points.Max(point => point.Milliseconds) : 0;
        double maximum = largest <= 25 ? 25 : Math.Ceiling(largest / 25) * 25;
        float axisWidth = graphics.MeasureString($"{maximum:0} ms", small).Width + 5 * scale;
        RectangleF plot = new(bounds.Left + axisWidth, headerY + small.GetHeight(graphics) + 8 * scale,
            Math.Max(1, bounds.Width - axisWidth), 54 * scale);
        for (int line = 0; line < 3; line++)
        {
            float y = plot.Top + plot.Height * line / 2;
            graphics.DrawLine(grid, plot.Left, y, plot.Right, y);
        }
        graphics.DrawString($"{maximum:0} ms", small, muted, bounds.Left, plot.Top - 6 * scale);
        graphics.DrawString("0 ms", small, muted, bounds.Left, plot.Bottom - 6 * scale);
        graphics.DrawString("-10 s", small, muted, plot.Left, plot.Bottom + 4 * scale);
        float rightWidth = graphics.MeasureString("agora", small).Width;
        graphics.DrawString("agora", small, muted, plot.Right - rightWidth, plot.Bottom + 4 * scale);

        FrameTimeChartGeometry geometry = new(bounds, plot, maximum, scale);
        if (points.Length < 2)
        {
            graphics.DrawString("Aguardando quadros", small, muted, plot.Left + 8 * scale, plot.Top + 15 * scale);
            return geometry;
        }

        if (drawCurve)
        {
            DrawCurve(graphics, geometry, points, 0);
        }
        return geometry;
    }

    public static void DrawCurve(Graphics graphics, FrameTimeChartGeometry geometry,
        FrameTimePoint[] points, double ageShift)
    {
        if (points.Length < 2)
        {
            return;
        }
        RectangleF plot = geometry.Plot;
        PointF[] curve = points.Select(point => new PointF(
            plot.Left + (float)((10 - point.AgeSeconds - ageShift) / 10) * plot.Width,
            plot.Bottom - (float)(point.Milliseconds / geometry.Maximum) * plot.Height)).ToArray();
        using Pen trace = new(PulseDrawing.Magenta, 1.5f * geometry.Scale);
        var state = graphics.Save();
        graphics.SetClip(plot, System.Drawing.Drawing2D.CombineMode.Intersect);
        graphics.DrawLines(trace, curve);
        graphics.Restore(state);
    }
}
