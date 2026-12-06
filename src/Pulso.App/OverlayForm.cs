using Pulso.Contracts;

namespace Pulso.App;

internal sealed class OverlayForm : Form
{
    private readonly AppSettings settings;
    private TelemetrySnapshot? snapshot;
    private readonly AnimatedOverlaySurface renderer = new();
    private readonly FrameAnimation animation;
    private Bitmap? surface => renderer.Image;
    internal int AnimationFramesPresented { get; private set; }
    internal bool IsAnimationRunning => animation.Enabled;
    private readonly System.Windows.Forms.Timer hoverTimer = new() { Interval = 100 };
    private float cornerRadius;
    private bool transparentForHover;
    private readonly Func<Point?> cursorReader;
    internal bool IsTransparentForHover => transparentForHover;
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public event Action? ToggleRequested;
    public bool HotkeyRegistered { get; private set; }

    public OverlayForm(AppSettings settings, Func<Point?>? cursorReader = null)
    {
        this.settings = settings;
        this.cursorReader = cursorReader ?? ReadCursor;
        animation = new FrameAnimation(this, AnimateFrame);
        Text = "Pulse — overlay";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        hoverTimer.Tick += (_, _) => PollHover();
        ApplySettings();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            // Layered + transparent + tool window + no activation.
            parameters.ExStyle |= 0x8 | 0x80000 | 0x20 | 0x80 | 0x08000000;
            return parameters;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        HotkeyRegistered = NativeMethods.RegisterHotKey(Handle, 1, 0x4000 | 0x2 | 0x4, (uint)Keys.F10);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        NativeMethods.UnregisterHotKey(Handle, 1);
        animation.Enabled = false;
        base.OnHandleDestroyed(e);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        hoverTimer.Enabled = Visible && settings.HideOnMouseOver;
        if (!Visible)
        {
            transparentForHover = false;
        }
        if (Visible && !transparentForHover)
        {
            RenderSurface();
        }
        UpdateAnimationState();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        EnsureOnTop();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplySettings();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312)
        {
            ToggleRequested?.Invoke();
            return;
        }

        if (message.Msg == 0x0084)
        {
            message.Result = new IntPtr(-1);
            return;
        }

        base.WndProc(ref message);
    }

    public void ApplySettings()
    {
        Rectangle screen = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        Location = new Point(screen.Left + settings.MarginX, screen.Top + settings.MarginY);
        hoverTimer.Enabled = Visible && settings.HideOnMouseOver;
        RenderSurface();
    }

    public void UpdateTelemetry(TelemetrySnapshot? data)
    {
        snapshot = data;
        renderer.Accept(data);
        if (Visible && !transparentForHover)
        {
            RenderSurface();
        }
        UpdateAnimationState();
    }

    public void EnsureOnTop()
    {
        if (!IsHandleCreated || !Visible || IsDisposed)
        {
            return;
        }

        // Restore native Z-order without activating the overlay or stealing keyboard focus.
        if (!NativeMethods.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10))
        {
            System.Diagnostics.Debug.WriteLine(
                $"Pulso: não foi possível restaurar a sobreposição ({System.Runtime.InteropServices.Marshal.GetLastWin32Error()}).");
        }
    }

    private void RenderSurface()
    {
        int renderDpi = DeviceDpi;
        renderer.Update(settings, snapshot, renderDpi);
        Bitmap replacement = surface!;
        Rectangle screen = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
        double fit = Math.Min(1, Math.Min((screen.Width - settings.MarginX - 12.0) / replacement.Width,
            (screen.Height - settings.MarginY - 12.0) / replacement.Height));

        if (fit < 1)
        {
            renderDpi = Math.Max(1, (int)(DeviceDpi * fit));
            renderer.Update(settings, snapshot, renderDpi);
        }
        cornerRadius = 14 * renderDpi / 96f * settings.OverlayScalePercent / 100f;
        Size = surface!.Size;
        PresentSurface();
        UpdateAnimationState();
    }

    private void AnimateFrame()
    {
        if (Visible && !transparentForHover && settings.ShowFrameTime && settings.FpsEnabled)
        {
            renderer.DrawFrame();
            PresentCurrentOpacity();
            AnimationFramesPresented++;
        }
        UpdateAnimationState();
    }

    private void UpdateAnimationState()
    {
        animation.Enabled = IsHandleCreated && Visible && !transparentForHover && settings.ShowFrameTime &&
            settings.FpsEnabled && renderer.HasFrames;
    }

    private void PresentSurface()
    {
        if (IsHandleCreated && Visible && surface is not null)
        {
            if (!settings.HideOnMouseOver)
            {
                transparentForHover = false;
            }
            else if (cursorReader() is Point cursor)
            {
                transparentForHover = OverlayHover.Near(Bounds, cornerRadius, cursor);
            }
            PresentCurrentOpacity();
        }
        UpdateAnimationState();
    }

    private void PollHover()
    {
        if (IsHandleCreated && Visible && cursorReader() is Point cursor)
        {
            UpdateHover(cursor);
        }
    }

    private static Point? ReadCursor()
    {
        return NativeMethods.GetCursorPos(out Point cursor) ? cursor : null;
    }

    internal void UpdateHover(Point cursor)
    {
        bool hide = settings.HideOnMouseOver && Visible && OverlayHover.Near(Bounds, cornerRadius, cursor);
        if (hide == transparentForHover)
        {
            return;
        }

        transparentForHover = hide;
        if (!hide)
        {
            RenderSurface();
        }
        else
        {
            PresentCurrentOpacity();
        }
        UpdateAnimationState();
    }

    private void PresentCurrentOpacity()
    {
        if (IsHandleCreated && Visible && surface is not null)
        {
            // Keep the window and its bounds alive at alpha zero, so leaving the area restores it.
            LayeredWindow.Update(Handle, surface, Location, transparentForHover ? (byte)0 : (byte)255);
            EnsureOnTop();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            hoverTimer.Stop();
            hoverTimer.Dispose();
            animation.Dispose();
            renderer.Dispose();
        }

        base.Dispose(disposing);
    }
}
