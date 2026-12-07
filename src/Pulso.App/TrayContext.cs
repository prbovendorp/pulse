using System.Text.Json;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class TrayContext : ApplicationContext
{
    private readonly AppSettings settings = AppSettings.Load();
    private readonly OverlayForm overlay;
    private readonly GlobalHotkey hotkey;
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private readonly NotifyIcon tray;
    private readonly Icon icon;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private readonly CancellationTokenSource lifetime = new();
    private readonly BrowserTelemetry browserTelemetry = new();
    private readonly BrowserProcessResolver browserResolver = new();
    private readonly ToolStripMenuItem visibilityItem;
    private readonly ToolStripMenuItem fpsItem;
    private bool reading;
    private bool exiting;
    private TelemetrySnapshot? latest;
    private SettingsForm? settingsForm;
    private string connectionStatus = "Conectando ao coletor…";
    private long hardwareRefreshToken;

    public TrayContext(bool showSettings = false, bool startMinimized = false)
    {
        using Stream stream = typeof(TrayContext).Assembly.GetManifestResourceStream("Pulso.Icon")!;
        icon = new Icon(stream);
        if (startMinimized || settings.StartMinimized)
        {
            settings.OverlayVisible = false;
        }
        overlay = new OverlayForm(settings);
        hotkey = new GlobalHotkey(ToggleOverlay);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
        if (settings.OverlayVisible)
        {
            overlay.Show();
        }
        else
        {
            _ = overlay.Handle;
        }

        ContextMenuStrip menu = new();
        visibilityItem = new ToolStripMenuItem("Mostrar overlay", null, (_, _) => ToggleOverlay())
        {
            Checked = settings.OverlayVisible
        };
        fpsItem = new ToolStripMenuItem("Medir FPS", null, (_, _) => ToggleFps())
        {
            Checked = settings.FpsEnabled
        };
        menu.Items.Add(visibilityItem);
        menu.Items.Add(fpsItem);
        menu.Items.Add("Configurações", null, (_, _) => OpenSettings());
        menu.Items.Add("Instalar extensão de vídeo (Chrome / Edge)…", null, (_, _) => BrowserIntegrationSetup.ShowInstructions());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Instalar / atualizar coletor…", null, (_, _) => ServiceSetup.RequestElevation(remove: false));
        menu.Items.Add("Remover coletor…", null, (_, _) => ServiceSetup.RequestElevation(remove: true));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => ExitThread());

        tray = new NotifyIcon
        {
            Icon = icon,
            Text = "Pulse — conectando",
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.DoubleClick += (_, _) => OpenSettings();
        timer.Interval = RefreshInterval();
        timer.Tick += async (_, _) => await RefreshAsync();
        timer.Start();
        _ = browserTelemetry.ListenAsync(lifetime.Token);

        if (!hotkey.Registered)
        {
            tray.ShowBalloonTip(5000, "Pulse — atalho indisponível",
                $"Ctrl + Alt + F10 não pôde ser registrado (erro {hotkey.Error}). Verifique se outro aplicativo usa a combinação. Use a bandeja para mostrar ou ocultar.", ToolTipIcon.Warning);
        }

        if (showSettings || (!startMinimized && !settings.StartMinimized && !ServiceSetup.IsInstalled()))
        {
            OpenSettings();
        }

        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        timer.Interval = RefreshInterval();
        if (!exiting)
        {
            // Z-order must recover even while the collector is slow or disconnected.
            overlay.EnsureOnTop();
        }

        if (reading || exiting)
        {
            return;
        }

        reading = true;
        bool measureFps = settings.FpsEnabled && (settings.OverlayVisible || settingsForm?.Visible == true);
        int processId = NativeMethods.ForegroundProcessId();
        BrowserTarget target = new(processId, 0, processId);

        try
        {
            target = measureFps ? await browserResolver.ResolveAsync(processId) : target;
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            TelemetryRequest request = new(Protocol.Version, target.PresentationProcessId, measureFps,
                settings.GpuIds.FirstOrDefault(), settings.UpdateIntervalMs, hardwareRefreshToken, settings.ShowFrameTime && (settings.OverlayVisible || settingsForm?.Visible == true));
            TelemetrySnapshot data = await TelemetryClient.ReadAsync(request, timeout.Token);

            if (exiting)
            {
                return;
            }

            // Do not display a previous application's FPS after a focus change.
            latest = BrowserTelemetry.Apply(data,
                browserTelemetry.Get(target.RootProcessId, DateTimeOffset.UtcNow), target.IsBrowser, measureFps);

            if (NativeMethods.ForegroundProcessId() != processId)
            {
                latest = latest with
                {
                    Fps = null,
                    FrameTimes = [],
                    FrameTimeSource = "",
                    FpsStatus = "Janela em primeiro plano mudou; aguardando nova leitura"
                };
            }
            if (TemperatureRecords.Update(settings, data))
            {
                SaveSettings();
            }
            connectionStatus = data.CollectorRevision >= 6 ? "Coletor conectado" :
                "Atualize o coletor para registrar consumo, memória e sinais de limitação térmica.";
            tray.Text = "Pulse — monitorando";
            overlay.UpdateTelemetry(latest);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or
            UnauthorizedAccessException or JsonException)
        {
            if (exiting)
            {
                return;
            }

            latest = BrowserTelemetry.Apply(new TelemetrySnapshot(),
                browserTelemetry.Get(target.RootProcessId, DateTimeOffset.UtcNow), target.IsBrowser, measureFps);

            if (NativeMethods.ForegroundProcessId() != processId)
            {
                latest = latest with { Fps = null, FrameTimes = [], FrameTimeSource = "" };
            }
            connectionStatus = "Coletor indisponível. Instale ou inicie o serviço pela bandeja.";
            tray.Text = "Pulse — coletor indisponível";
            overlay.UpdateTelemetry(latest);
        }
        finally
        {
            reading = false;
        }

        if (settingsForm?.Visible == true)
        {
            settingsForm.UpdateStatus(latest, connectionStatus);
        }
    }

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private void OnDisplaysChanged(object? sender, EventArgs e)
    {
        if (!exiting && overlay.IsHandleCreated)
        {
            overlay.BeginInvoke(new Action(overlay.ApplySettings));
        }
    }

    private void ToggleOverlay()
    {
        settings.OverlayVisible = !settings.OverlayVisible;
        visibilityItem.Checked = settings.OverlayVisible;
        overlay.Visible = settings.OverlayVisible;
        SaveSettings();
    }

    private void ToggleFps()
    {
        settings.FpsEnabled = !settings.FpsEnabled;
        fpsItem.Checked = settings.FpsEnabled;

        if (latest is not null)
        {
            latest = latest with { Fps = null, FrameTimes = [], FrameTimeSource = "" };
            overlay.UpdateTelemetry(latest);
        }

        SaveSettings();
        timer.Interval = RefreshInterval();
    }

    private void OpenSettings()
    {
        if (settingsForm is null || settingsForm.IsDisposed)
        {
            settingsForm = new SettingsForm(settings, icon, () =>
            {
                timer.Interval = RefreshInterval();
                overlay.Visible = settings.OverlayVisible;
                visibilityItem.Checked = settings.OverlayVisible;
                overlay.ApplySettings();
                SaveSettings();
            }, RequestHardwareRefresh);
        }

        settingsForm.UpdateStatus(latest, connectionStatus);
        settingsForm.Show();
        settingsForm.WindowState = FormWindowState.Normal;
        settingsForm.Activate();
        timer.Interval = RefreshInterval();
    }

    private long RequestHardwareRefresh()
    {
        hardwareRefreshToken = Math.Max(hardwareRefreshToken + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        _ = RefreshAsync();
        return hardwareRefreshToken;
    }

    private void SaveSettings()
    {
        try
        {
            settings.Save();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            tray.ShowBalloonTip(4000, "Pulse", "Não foi possível salvar as configurações.", ToolTipIcon.Warning);
        }
    }

    private int RefreshInterval()
    {
        return settings.FpsEnabled && settings.ShowFrameTime && (settings.OverlayVisible || settingsForm?.Visible == true)
            ? 200 : settings.UpdateIntervalMs;
    }

    protected override void ExitThreadCore()
    {
        exiting = true;
        lifetime.Cancel();
        timer.Stop();
        timer.Dispose();
        settingsForm?.Dispose();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        hotkey.Dispose();
        overlay.Dispose();
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        icon.Dispose();
        base.ExitThreadCore();
    }
}
