using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Pulso.App;
using Pulso.Contracts;

internal static class OverlayChecks
{
    private static readonly TelemetrySnapshot Sample = new()
    {
        CpuTemperature = 48,
        CpuClockMhz = 4200,
        RamUsedGb = 9.2,
        RamTotalGb = 32,
        GpuTemperature = 52,
        GpuClockMhz = 1800,
        VramUsedGb = 2.1,
        VramTotalGb = 8,
        Fps = 60
    };

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public static void Run(string? previewPath)
    {
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                VerifyRendering(previewPath);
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
            throw new InvalidOperationException("Falha na verificação do overlay.", failure);
        }
    }

    private static void VerifyRendering(string? previewPath)
    {
        AppSettings settings = new() { ShowFrameTime = false };
        VerifyFpsColors();
        using OverlayForm overlay = new(settings);
        _ = overlay.Handle;
        foreach (Screen screen in Screen.AllScreens)
        {
            settings.OverlayMonitor = screen.DeviceName;
            overlay.ApplySettings();
            if (overlay.Location != new Point(screen.Bounds.Left + settings.MarginX, screen.Bounds.Top + settings.MarginY))
            {
                throw new InvalidOperationException("Overlay deve usar a origem do monitor escolhido.");
            }
        }
        settings.OverlayMonitor = "monitor desconectado";
        overlay.ApplySettings();
        Rectangle primary = Screen.PrimaryScreen!.Bounds;
        if (overlay.Location != new Point(primary.Left + settings.MarginX, primary.Top + settings.MarginY))
        {
            throw new InvalidOperationException("Monitor ausente deve retornar à tela principal.");
        }
        settings.OverlayMonitor = "";

        long styles = GetWindowLongPtr(overlay.Handle, -20).ToInt64();

        if ((styles & 0x080800A0) != 0x080800A0 || !overlay.TopMost || overlay.ShowInTaskbar)
        {
            throw new InvalidOperationException("Overlay precisa ser transparente, sem ativação e sem botão na barra de tarefas.");
        }

        foreach (string family in AppSettings.FontOptions)
        {
            settings.FontFamily = family;
            using Font installedFont = new(family, 13);

            if (!installedFont.Name.Equals(family, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Fonte não instalada para comparação: {family}");
            }

            using Bitmap bitmap = OverlayRenderer.Render(settings, Sample, 96);
            VerifyPixels(bitmap, 55);
            using Bitmap highDpi = OverlayRenderer.Render(settings, Sample, 144);

            if (highDpi.Width < bitmap.Width * 1.4 || highDpi.Height < bitmap.Height * 1.4)
            {
                throw new InvalidOperationException("A renderização não acompanhou a escala de DPI.");
            }

            overlay.ApplySettings();
            overlay.Show();
            overlay.UpdateTelemetry(Sample);
            VerifyTopmost(overlay, "depois de desenhar os dados");
            overlay.UpdateTelemetry(null);
            VerifyTopmost(overlay, "com sensores indisponíveis");
            overlay.Hide();
            overlay.Show();
            VerifyTopmost(overlay, "depois de ocultar e mostrar");
            NativeMethods.SetWindowPos(overlay.Handle, new IntPtr(-2), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
            overlay.EnsureOnTop();
            VerifyTopmost(overlay, "depois de perder a prioridade de sobreposição");
            overlay.Hide();
        }

        settings.FontFamily = "Bahnschrift";
        settings.BackgroundOpacity = 25;
        using (Bitmap lighter = OverlayRenderer.Render(settings, Sample, 96))
        {
            VerifyPixels(lighter, 25);
        }

        settings.BackgroundOpacity = 80;
        using (Bitmap darker = OverlayRenderer.Render(settings, Sample, 96))
        {
            VerifyPixels(darker, 80);
        }

        settings.BackgroundOpacity = 55;

        if (previewPath is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(previewPath)!);
            using Bitmap preview = OverlayRenderer.Render(settings, Sample, 96);
            preview.Save(previewPath, System.Drawing.Imaging.ImageFormat.Png);
            CreateFontComparison(Path.Combine(Path.GetDirectoryName(previewPath)!, "font-options.png"));
            CreateFpsComparison(Path.Combine(Path.GetDirectoryName(previewPath)!, "fps-colors.png"));
        }

        Console.WriteLine("OK: Cinco fontes reais, cinco linhas, cantos transparentes, alfa do fundo, texto opaco, DPI e UpdateLayeredWindow.");
    }

    private static void VerifyFpsColors()
    {
        (double? Value, Color Expected)[] cases =
        [
            (0, Color.FromArgb(255, 77, 94)),
            (29, Color.FromArgb(255, 77, 94)),
            (30, Color.FromArgb(255, 202, 40)),
            (59, Color.FromArgb(255, 202, 40)),
            (60, Color.FromArgb(48, 215, 120)),
            (120, Color.FromArgb(48, 215, 120)),
            (121, Color.FromArgb(36, 189, 255)),
            (59.9, Color.FromArgb(48, 215, 120)),
            (120.1, Color.FromArgb(48, 215, 120)),
            (null, Color.FromArgb(248, 250, 252)),
            (double.NaN, Color.FromArgb(248, 250, 252)),
            (-1, Color.FromArgb(248, 250, 252))
        ];

        foreach ((double? value, Color expected) in cases)
        {
            if (OverlayRenderer.FpsColor(value) != expected)
            {
                throw new InvalidOperationException($"Cor incorreta para FPS {value}.");
            }
        }

        foreach (int value in new[] { 24, 45, 90, 144 })
        {
            using Bitmap bitmap = OverlayRenderer.Render(new AppSettings { ShowFrameTime = false }, Sample with { Fps = value }, 96);
            Color expected = OverlayRenderer.FpsColor(value);
            bool hasExpectedPixels = false;

            for (int y = bitmap.Height - 45; y < bitmap.Height - 14; y++)
            {
                for (int x = 80; x < bitmap.Width - 14; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    hasExpectedPixels |= pixel.A >= 250 && Math.Abs(pixel.R - expected.R) <= 2 &&
                        Math.Abs(pixel.G - expected.G) <= 2 && Math.Abs(pixel.B - expected.B) <= 2;
                }
            }

            if (!hasExpectedPixels)
            {
                throw new InvalidOperationException($"O valor de FPS {value} não foi desenhado na cor esperada.");
            }
        }

        Console.WriteLine("OK: Cores de FPS nos limites 30, 60 e 120, arredondamento, indisponibilidade e pixels reais.");
    }

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private static void CreateFpsComparison(string path)
    {
        using Bitmap comparison = new(1140, 330);
        using Graphics graphics = Graphics.FromImage(comparison);
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        graphics.Clear(Color.FromArgb(240, 244, 248));
        using Font title = new("Segoe UI", 19, FontStyle.Bold);
        using Font caption = new("Segoe UI", 10);
        using SolidBrush ink = new(Color.FromArgb(27, 41, 57));
        graphics.DrawString("PULSO / destaque e cores do FPS", title, ink, 24, 15);
        graphics.DrawString("Bahnschrift: rótulo 13 pt, valor 16 pt. Exemplos com valores simulados.", caption, ink, 26, 53);
        int[] values = [24, 45, 90, 144];
        string[] ranges = ["Abaixo de 30", "30 a 59", "60 a 120", "Acima de 120"];

        for (int index = 0; index < values.Length; index++)
        {
            int x = 24 + index * 280;
            graphics.DrawString(ranges[index], caption, ink, x, 88);
            Rectangle scene = new(x, 113, 260, 194);
            using LinearGradientBrush wallpaper = new(scene, Color.FromArgb(92, 141, 175), Color.FromArgb(196, 162, 149), 30f);
            graphics.FillRectangle(wallpaper, scene);
            using Pen grid = new(Color.FromArgb(55, 255, 255, 255));

            for (int line = 0; line < 7; line++)
            {
                graphics.DrawLine(grid, scene.Left, scene.Top + line * 30, scene.Right, scene.Top + line * 30);
                graphics.DrawLine(grid, scene.Left + line * 50, scene.Top, scene.Left + line * 50, scene.Bottom);
            }

            using Bitmap overlay = OverlayRenderer.Render(new AppSettings { ShowFrameTime = false }, Sample with { Fps = values[index] }, 96);
            graphics.DrawImageUnscaled(overlay, x + 8, scene.Top + 9);
        }

        comparison.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void VerifyTopmost(OverlayForm overlay, string phase)
    {
        long styles = GetWindowLongPtr(overlay.Handle, -20).ToInt64();

        if ((styles & 0x8) == 0)
        {
            throw new InvalidOperationException($"Overlay perdeu o estado nativo de sempre no topo {phase}.");
        }
    }

    private static void VerifyPixels(Bitmap bitmap, int opacity)
    {
        int expectedAlpha = (int)Math.Round(opacity * 255 / 100.0);
        Color background = bitmap.GetPixel(bitmap.Width - 5, bitmap.Height / 2);

        if (bitmap.GetPixel(0, 0).A != 0 || Math.Abs(background.A - expectedAlpha) > 1)
        {
            throw new InvalidOperationException("Cantos devem ser transparentes e o fundo deve respeitar a opacidade.");
        }

        int bandHeight = (bitmap.Height - 21) / 5;

        for (int row = 0; row < 5; row++)
        {
            bool opaqueText = false;

            for (int y = 14 + row * bandHeight; y < Math.Min(bitmap.Height - 14, 14 + (row + 1) * bandHeight); y++)
            {
                for (int x = 14; x < bitmap.Width - 14; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    opaqueText |= pixel.A >= 250 && pixel.G > 100;
                }
            }

            if (!opaqueText)
            {
                throw new InvalidOperationException($"Texto opaco não encontrado na linha {row + 1}.");
            }
        }
    }

    private static void CreateFontComparison(string path)
    {
        using Bitmap comparison = new(920, 870);
        using Graphics graphics = Graphics.FromImage(comparison);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        graphics.Clear(Color.FromArgb(240, 244, 248));
        using Font title = new("Segoe UI", 22, FontStyle.Bold);
        using Font label = new("Segoe UI", 12, FontStyle.Bold);
        using Font note = new("Segoe UI", 10);
        using SolidBrush ink = new(Color.FromArgb(27, 41, 57));
        graphics.DrawString("PULSO / escolha a fonte", title, ink, 28, 20);
        graphics.DrawString("Mesmo tamanho e fundo em todas as opções. Valores simulados.", note, ink, 30, 63);

        for (int index = 0; index < AppSettings.FontOptions.Length; index++)
        {
            int left = 28 + index % 2 * 448;
            int top = 110 + index / 2 * 240;
            string family = AppSettings.FontOptions[index];
            graphics.DrawString($"{index + 1}. {family}", label, ink, left, top);
            Rectangle scene = new(left, top + 31, 416, 190);
            using LinearGradientBrush wallpaper = new(scene, Color.FromArgb(92, 141, 175), Color.FromArgb(196, 162, 149), 30f);
            graphics.FillRectangle(wallpaper, scene);
            using Pen grid = new(Color.FromArgb(55, 255, 255, 255));

            for (int line = 0; line < 7; line++)
            {
                graphics.DrawLine(grid, scene.Left, scene.Top + line * 30, scene.Right, scene.Top + line * 30);
                graphics.DrawLine(grid, scene.Left + line * 65, scene.Top, scene.Left + line * 65, scene.Bottom);
            }

            AppSettings settings = new() { FontFamily = family, FontSize = 13, BackgroundOpacity = 55 };
            using Bitmap overlay = OverlayRenderer.Render(settings, Sample, 96);
            graphics.DrawImageUnscaled(overlay, left + 14, top + 43);
        }

        graphics.DrawString("FUNDO\n55% opaco / 45% transparente\nCantos arredondados\nTexto suavizado e opaco\nCliques atravessam o painel", note, ink, 490, 630);
        graphics.DrawString("Fonte e opacidade ajustáveis nas configurações do Pulso.", note, ink, 30, 842);
        comparison.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
}
