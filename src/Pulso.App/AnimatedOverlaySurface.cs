using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class AnimatedOverlaySurface : IDisposable
{
    private readonly FrameTimePlayback playback;
    private Bitmap? background;
    private FrameTimeChartGeometry? chart;
    private Font? font;
    private Color panelBackground;
    public Bitmap? Image { get; private set; }
    public bool HasFrames => chart is not null && playback.HasFrames;

    public AnimatedOverlaySurface(Func<double>? clock = null)
    {
        playback = new FrameTimePlayback(clock);
    }

    public void Accept(TelemetrySnapshot? snapshot)
    {
        playback.Accept(snapshot);
    }

    public void Update(AppSettings settings, TelemetrySnapshot? snapshot, int dpi)
    {
        Accept(snapshot);
        background?.Dispose();
        Image?.Dispose();
        font?.Dispose();
        background = OverlayRenderer.Render(settings, snapshot, dpi, out chart, drawCurve: false);
        Image = (Bitmap)background.Clone();
        float scale = dpi / 96f * settings.OverlayScalePercent / 100f;
        panelBackground = OverlayRenderer.PanelBackground(settings);
        font = new Font(settings.FontFamily, settings.FontSize * scale, FontStyle.Regular, GraphicsUnit.Point);
        DrawFrame();
    }

    // The text, axes and background are cached; only the plot is redrawn for animation.
    public void DrawFrame()
    {
        if (Image is null || background is null || chart is null || font is null)
        {
            return;
        }
        using Graphics graphics = Graphics.FromImage(Image);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        Rectangle area = Rectangle.Intersect(Rectangle.Ceiling(chart.Bounds), new Rectangle(Point.Empty, Image.Size));
        graphics.CompositingMode = CompositingMode.SourceCopy;
        graphics.DrawImage(background, area, area, GraphicsUnit.Pixel);
        graphics.CompositingMode = CompositingMode.SourceOver;
        if (playback.HasFrames)
        {
            FrameTimeChart.DrawCurve(graphics, chart, playback.Points, playback.AgeShift);
        }
        else if (playback.Points.Length >= 2)
        {
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            using SolidBrush fill = new(panelBackground);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.FillRectangle(fill, area);
            graphics.CompositingMode = CompositingMode.SourceOver;
            FrameTimeChart.Draw(graphics, chart.Bounds, font, [], chart.Scale);
        }
    }

    public void Dispose()
    {
        Image?.Dispose();
        background?.Dispose();
        font?.Dispose();
    }
}
