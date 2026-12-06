using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Pulso.Contracts;

namespace Pulso.App;

// The same renderer draws the real overlay and its previews.
internal static class OverlayRenderer
{
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public static Bitmap Render(AppSettings settings, TelemetrySnapshot? data, int dpi)
    {
        return Render(settings, data, dpi, out _);
    }

    public static Bitmap Render(AppSettings settings, TelemetrySnapshot? data, int dpi,
        out FrameTimeChartGeometry? chart, bool drawCurve = true)
    {
        chart = null;
        float scale = dpi / 96f * settings.OverlayScalePercent / 100f;
        using Font font = new(settings.FontFamily, settings.FontSize * scale, FontStyle.Regular, GraphicsUnit.Point);
        using Font titleFont = new(settings.FontFamily, settings.FontSize * scale * 1.1f, FontStyle.Bold, GraphicsUnit.Point);
        using Font fpsFont = new(settings.FontFamily, settings.FontSize * scale * 17.6f / 13f,
            FontStyle.Regular, GraphicsUnit.Point);
        using Bitmap measureBitmap = new(1, 1);
        using Graphics measure = Graphics.FromImage(measureBitmap);
        using StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.NoWrap;
        OverlayRow[] rows = OverlayLayout.BuildRows(settings, data);
        string title = AppSettings.CleanTitle(settings.OverlayTitle);
        float padding = 14 * scale;
        float labelWidth = rows.Max(row => measure.MeasureString(row.Label, font, PointF.Empty, format).Width);
        float valueLeft = padding + labelWidth + 17 * scale;

        // Reserve space for normal readings so the panel does not resize at every update.
        string[] widthSamples = [.. rows.Select(row => row.Value), "100 %  |  100 °C  |  5,00 GHz",
            "99,9 / 128 GB  |  9999 MT/s", "100 %  |  100 °C  |  9999 MHz"];
        float valueWidth = widthSamples.Max(value => measure.MeasureString(value, font, PointF.Empty, format).Width);
        valueWidth = Math.Max(valueWidth, measure.MeasureString(rows[^1].Value, fpsFont, PointF.Empty, format).Width);
        float rowHeight = font.GetHeight(measure) + 7 * scale;
        float titleHeight = title.Length > 0 ? titleFont.GetHeight(measure) + 10 * scale : 0;
        float titleWidth = title.Length > 0 ? measure.MeasureString(title, titleFont, PointF.Empty, format).Width : 0;
        int width = (int)Math.Ceiling(Math.Max(valueLeft + valueWidth + padding, titleWidth + padding * 2 + (title.Length > 0 ? 100 * scale : 0)));
        int height = (int)Math.Ceiling(padding * 2 + titleHeight + rowHeight * (rows.Length - 1) + fpsFont.GetHeight(measure));
        bool showGraph = settings.ShowFrameTime && settings.FpsEnabled;
        int graphHeight = (int)Math.Ceiling(121 * scale);
        int graphTop = height - (int)Math.Ceiling(padding) + 8 * (int)Math.Ceiling(scale);
        if (showGraph)
        {
            height += graphHeight;
        }

        Bitmap bitmap = new(width, height, PixelFormat.Format32bppPArgb);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.CompositingQuality = CompositingQuality.HighQuality;

        using GraphicsPath panel = RoundedRectangle(new RectangleF(0.5f, 0.5f, width - 1, height - 1), 14 * scale);
        using SolidBrush background = new(PanelBackground(settings));
        graphics.FillPath(background, panel);

        if (title.Length > 0)
        {
            graphics.DrawString(title, titleFont, Brushes.WhiteSmoke, padding, padding, format);
            PulseDrawing.Cardiogram(graphics, new RectangleF(padding + titleWidth + 16 * scale,
                padding + 2 * scale, 65 * scale, 16 * scale), 1.7f * scale);
        }

        for (int index = 0; index < rows.Length; index++)
        {
            OverlayRow row = rows[index];
            float y = padding + titleHeight + index * rowHeight;
            bool isFps = row.IsFps;
            Font valueFont = isFps ? fpsFont : font;
            float labelY = isFps ? y + Baseline(fpsFont, measure) - Baseline(font, measure) : y;
            using SolidBrush labelBrush = new(row.LabelColor);
            using SolidBrush valueBrush = new(isFps ? FpsColor(data?.Fps) : Color.FromArgb(248, 250, 252));
            graphics.DrawString(row.Label, font, labelBrush, padding, labelY, format);
            graphics.DrawString(row.Value, valueFont, valueBrush, valueLeft, y, format);
        }

        if (showGraph)
        {
            chart = FrameTimeChart.Draw(graphics, new RectangleF(padding, graphTop, width - padding * 2, graphHeight),
                font, data?.FrameTimes, scale, drawCurve);
        }

        return bitmap;
    }

    internal static Color FpsColor(double? fps)
    {
        if (!fps.HasValue || !double.IsFinite(fps.Value) || fps.Value < 0)
        {
            return Color.FromArgb(248, 250, 252);
        }

        // Classify the integer displayed on screen, avoiding a yellow "60" from a 59.9 reading.
        double displayedFps = Math.Round(fps.Value);

        if (displayedFps < 30)
        {
            return Color.FromArgb(255, 77, 94);
        }

        if (displayedFps < 60)
        {
            return Color.FromArgb(255, 202, 40);
        }

        if (displayedFps <= 120)
        {
            return Color.FromArgb(48, 215, 120);
        }

        return Color.FromArgb(36, 189, 255);
    }

    internal static Color PanelBackground(AppSettings settings)
    {
        int alpha = (int)Math.Round(Math.Clamp(settings.BackgroundOpacity, 20, 85) * 255 / 100.0);
        return Color.FromArgb(alpha, 15, 22, 31);
    }

    private static float Baseline(Font font, Graphics graphics)
    {
        return font.SizeInPoints * graphics.DpiY / 72f *
            font.FontFamily.GetCellAscent(font.Style) / font.FontFamily.GetEmHeight(font.Style);
    }

    private static GraphicsPath RoundedRectangle(RectangleF rectangle, float radius)
    {
        float diameter = radius * 2;
        GraphicsPath path = new();
        path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
        path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

}
