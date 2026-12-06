using Pulso.App;
using Pulso.Contracts;

internal static class HoverChecks
{
    public static void Run()
    {
        static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        Rectangle bounds = new(100, 100, 200, 150);
        Check(OverlayHover.Contains(bounds, 14, new Point(200, 170)), "Centro do painel deve detectar o cursor.");
        Check(!OverlayHover.Contains(bounds, 14, new Point(100, 100)), "Canto vazio arredondado não deve ocultar.");
        Check(!OverlayHover.Contains(bounds, 14, new Point(300, 170)), "Cursor fora do painel não deve ocultar.");
        Check(OverlayHover.Near(bounds, 14, new Point(305, 170)), "A região ampliada deve antecipar a aproximação.");
        Check(!OverlayHover.Near(bounds, 14, new Point(312, 170)), "O acréscimo de sensibilidade precisa ser limitado.");
        Check(OverlayHover.Contains(new Rectangle(-1920, 0, 200, 150), 14, new Point(-1800, 60)),
            "A detecção deve aceitar coordenadas negativas de monitor.");

        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                Point cursor = new(-5000, -5000);
                AppSettings settings = new() { HideOnMouseOver = true };
                using OverlayForm overlay = new(settings, () => cursor);
                overlay.Show();
                Check(!overlay.IsTransparentForHover, "Overlay precisa iniciar visível com cursor fora.");
                cursor = new Point(overlay.Left + overlay.Width / 2, overlay.Top + overlay.Height / 2);
                PumpMessages(250);
                Check(overlay.IsTransparentForHover && overlay.Visible, "Alfa zero deve manter janela e timer ativos.");
                overlay.UpdateTelemetry(new TelemetrySnapshot { Fps = 60 });
                Check(overlay.IsTransparentForHover, "Atualização de dados não pode fazer o painel piscar sob o cursor.");
                for (int index = 0; index < 1000; index++)
                {
                    overlay.UpdateHover(cursor);
                }
                Check(overlay.IsTransparentForHover, "Cursor parado deve preservar transparência.");
                cursor = new Point(-5000, -5000);
                PumpMessages(250);
                Check(!overlay.IsTransparentForHover, "Sair da área deve restaurar o painel.");
                cursor = new Point(overlay.Left + overlay.Width / 2, overlay.Top + overlay.Height / 2);
                overlay.UpdateHover(cursor);
                settings.HideOnMouseOver = false;
                overlay.ApplySettings();
                Check(!overlay.IsTransparentForHover, "Desativar a opção deve restaurar imediatamente.");
                overlay.Hide();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException("Falha na transparência ao passar o mouse.", failure);
        }

        BrowserInstallation[] browsers = BrowserLauncher.FindInstalled();
        Check(browsers.All(browser => File.Exists(browser.Executable) &&
            browser.ExtensionsPage is "chrome://extensions/" or "edge://extensions/"),
            "Assistente deve abrir somente páginas internas nos executáveis detectados.");
        Console.WriteLine("OK: Transparência ao entrar/sair, cantos, monitor, atualização sem piscar e detecção dos navegadores.");
    }

    private static void PumpMessages(int milliseconds)
    {
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < milliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
