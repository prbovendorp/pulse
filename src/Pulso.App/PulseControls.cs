using System.Drawing.Drawing2D;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class PulseCard : TableLayoutPanel
{
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public PulseCard()
    {
        DoubleBuffered = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Dock = DockStyle.Top;
        Padding = new Padding(16);
        Margin = new Padding(0, 0, 0, 14);
        ColumnCount = 1;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath outline = PulseDrawing.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), 12);
        using SolidBrush fill = new(BackColor);
        e.Graphics.FillPath(fill, outline);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath outline = PulseDrawing.Rounded(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 12);
        using Pen border = new(SystemInformation.HighContrast ? SystemColors.WindowText :
            Color.FromArgb(100, 123, 146));
        e.Graphics.DrawPath(border, outline);
    }
}

internal sealed class PulseHeader : Control
{
    private readonly Bitmap logo;

    public PulseHeader(Icon icon)
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        using Icon large = new(icon, new Size(64, 64));
        logo = large.ToBitmap();
        AccessibleName = "Pulse";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawImage(logo, new Rectangle(12, 9, 48, 48));
        using Font wordmark = new("Segoe UI", 25, FontStyle.Bold);
        using SolidBrush text = new(ForeColor);
        e.Graphics.DrawString("Pulse", wordmark, text, 72, 10);
        if (Width > 320)
        {
            PulseDrawing.Cardiogram(e.Graphics, new RectangleF(210, 25, Width - 240, 22), 2);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            logo.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal sealed class OverlayPreview : Control
{
    private readonly AppSettings settings;
    private readonly AnimatedOverlaySurface renderer = new();
    private readonly FrameAnimation animation;
    private Bitmap? image => renderer.Image;
    private float overlayScale = 1;
    private bool liveData;
    private Form? host;
    internal bool IsAnimationRunning => animation.Enabled;

    public OverlayPreview(AppSettings settings)
    {
        this.settings = settings;
        animation = new FrameAnimation(this, AnimateFrame);
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        MinimumSize = new Size(180, 180);
        AccessibleName = "Prévia do overlay";
    }

    public void RefreshPreview(TelemetrySnapshot? snapshot)
    {
        liveData = snapshot is not null;
        renderer.Update(settings, snapshot ?? IllustrativeData(), 96);
        overlayScale = settings.OverlayScalePercent / 100f;
        UpdateAnimationState();
        Invalidate();
    }

    private void AnimateFrame()
    {
        if (IsAnimationVisible())
        {
            renderer.DrawFrame();
            Invalidate();
        }
        UpdateAnimationState();
    }

    private void UpdateAnimationState()
    {
        animation.Enabled = IsHandleCreated && IsAnimationVisible() && liveData && settings.ShowFrameTime &&
            settings.FpsEnabled && renderer.HasFrames;
    }

    private bool IsAnimationVisible()
    {
        Form? window = host ?? FindForm();
        return Visible && window?.Visible == true && window.WindowState != FormWindowState.Minimized;
    }

    private void HostVisibilityChanged(object? sender, EventArgs e)
    {
        UpdateAnimationState();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        UpdateAnimationState();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        host = FindForm();
        if (host is not null)
        {
            host.VisibleChanged += HostVisibilityChanged;
            host.Resize += HostVisibilityChanged;
        }
        UpdateAnimationState();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        animation.Enabled = false;
        if (host is not null)
        {
            host.VisibleChanged -= HostVisibilityChanged;
            host.Resize -= HostVisibilityChanged;
            host = null;
        }
        base.OnHandleDestroyed(e);
    }

    internal static TelemetrySnapshot IllustrativeData()
    {
        return new TelemetrySnapshot
        {
            CpuName = "Core i7-12700H",
            CpuUsagePercent = 24,
            CpuTemperature = 72,
            CpuClockMhz = 3880,
            RamUsedGb = 19.7,
            RamTotalGb = 32,
            RamConfiguredSpeedsMtps = [4800],
            GpuId = "preview",
            GpuName = "RTX 3060",
            GpuUsagePercent = 68,
            GpuTemperature = 57,
            GpuClockMhz = 1702,
            VramUsedGb = 1.5,
            VramTotalGb = 6,
            VramClockMhz = 7001,
            Fps = 96,
            FrameTimes = Enumerable.Range(0, 100).Select(index => new FrameTimePoint(
                9.9 - index / 10.0, index is 23 or 78 ? 24 : 10.4 + Math.Sin(index * 3) * 0.5)).ToArray()
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath area = PulseDrawing.Rounded(new RectangleF(0, 0, Width - 1, Height - 1), 10);
        using LinearGradientBrush wallpaper = new(ClientRectangle, Color.FromArgb(22, 47, 80),
            Color.FromArgb(29, 93, 168), 35);
        e.Graphics.FillPath(wallpaper, area);
        e.Graphics.SetClip(area);
        using Pen ribbon = new(Color.FromArgb(65, 74, 157, 245), 32);
        e.Graphics.DrawBezier(ribbon, new Point(-30, Height), new Point(Width / 3, -30),
            new Point(Width, Height * 2), new Point(Width + 50, 30));
        if (image is not null)
        {
            float fit = Math.Min((Width - 24f) / (image.Width / overlayScale),
                (Height - 24f) / (image.Height / overlayScale));
            e.Graphics.DrawImage(image, new RectangleF(12, 12, image.Width * fit, image.Height * fit));
        }
        e.Graphics.ResetClip();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            animation.Dispose();
            renderer.Dispose();
        }
        base.Dispose(disposing);
    }
}
