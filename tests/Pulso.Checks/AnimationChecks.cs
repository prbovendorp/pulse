using System.Diagnostics;
using System.Runtime.InteropServices;
using Pulso.App;
using Pulso.Contracts;

internal static class AnimationChecks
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

        double clock = 10;
        TelemetrySnapshot sample = OverlayPreview.IllustrativeData() with { FrameTimeSource = "present:42:main" };
        FrameTimePlayback playback = new(() => clock);
        playback.Accept(sample);
        double initial = playback.AgeShift;
        clock += 1.0 / 30;
        Check(Math.Abs(playback.AgeShift - initial - 1.0 / 30) < 0.000001,
            "O gráfico deve avançar continuamente entre os pacotes de telemetria.");
        playback.Accept(sample);
        Check(playback.AgeShift > initial, "Reaplicar as configurações não pode reiniciar a posição da curva.");
        playback.Accept(sample with { FrameTimeSource = "video:100:aba2", FrameTimes = [new(1, 33.3), new(0, 33.3)] });
        Check(playback.Points.All(point => point.Milliseconds == 33.3), "Trocar de fonte não pode interpolar com o histórico anterior.");
        clock += 3;
        Check(!playback.HasFrames, "Dados antigos devem interromper a animação.");

        using AnimatedOverlaySurface surface = new(() => clock);
        surface.Update(new AppSettings(), sample, 96);
        using Bitmap before = (Bitmap)surface.Image!.Clone();
        Bitmap reused = surface.Image;
        clock += 1.0 / 30;
        surface.DrawFrame();
        Check(ReferenceEquals(reused, surface.Image), "A animação deve reutilizar a superfície.");
        int changed = 0;
        for (int y = 0; y < before.Height; y++)
        {
            for (int x = 0; x < before.Width; x++)
            {
                if (before.GetPixel(x, y) != surface.Image!.GetPixel(x, y))
                {
                    Check(y >= before.Height - 121, "Animar a curva não pode redesenhar os dados de CPU/GPU/FPS.");
                    changed++;
                }
            }
        }
        Check(changed > 0, "Redesenhar 30 vezes por segundo precisa mover os pixels da curva.");
        clock += 3;
        surface.DrawFrame();
        using (Bitmap expired = OverlayRenderer.Render(new AppSettings(), sample with { FrameTimes = [] }, 96))
        {
            for (int y = before.Height - 115; y < before.Height - 8; y++)
            {
                for (int x = 18; x < before.Width - 18; x++)
                {
                    Color actual = surface.Image!.GetPixel(x, y);
                    Color expected = expired.GetPixel(x, y);
                    Check(Math.Abs(actual.A - expected.A) <= 2 && Math.Abs(actual.R - expected.R) <= 2 &&
                        Math.Abs(actual.G - expected.G) <= 2 && Math.Abs(actual.B - expected.B) <= 2,
                        "Expirar precisa limpar os textos e preservar o alfa, com tolerância de quantização de 2/255.");
                }
            }
        }

        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                AppSettings settings = new() { HideOnMouseOver = true };
                Point cursor = new(-5000, -5000);
                using OverlayForm overlay = new(settings, () => cursor);
                overlay.Location = new Point(-4000, -4000);
                overlay.Show();
                overlay.UpdateTelemetry(sample);
                Pump(150);
                int startFrames = overlay.AnimationFramesPresented;
                using Process process = Process.GetCurrentProcess();
                TimeSpan cpu = process.TotalProcessorTime;
                Stopwatch elapsed = Stopwatch.StartNew();
                Pump(1100);
                double rate = (overlay.AnimationFramesPresented - startFrames) / elapsed.Elapsed.TotalSeconds;
                double cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds;
                Check(rate >= 26 && rate <= 35, $"Taxa nativa de animação fora da meta: {rate:0.0} FPS.");
                Check((GetWindowLongPtr(overlay.Handle, -20).ToInt64() & 0x8) != 0,
                    "Animação deve manter o overlay sempre no topo.");
                cursor = new Point(overlay.Left + overlay.Width / 2, overlay.Top + overlay.Height / 2);
                overlay.UpdateHover(cursor);
                int hiddenFrames = overlay.AnimationFramesPresented;
                Pump(150);
                Check(!overlay.IsAnimationRunning && overlay.AnimationFramesPresented == hiddenFrames,
                    "Transparência do mouse deve pausar a animação.");
                cursor = new Point(-5000, -5000);
                overlay.UpdateHover(cursor);
                Pump(100);
                Check(overlay.IsAnimationRunning, "Sair do hover deve retomar a animação.");
                overlay.Hide();
                Check(!overlay.IsAnimationRunning, "Ocultar o overlay deve parar o timer de animação.");
                overlay.Show();
                settings.ShowFrameTime = false;
                overlay.ApplySettings();
                Check(!overlay.IsAnimationRunning, "Desativar o gráfico deve parar a animação.");
                using Form previewWindow = new PreviewHost
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-4000, -4000),
                    ClientSize = new Size(500, 400),
                    ShowInTaskbar = false
                };
                using OverlayPreview preview = new(new AppSettings());
                previewWindow.Controls.Add(preview);
                previewWindow.Show();
                preview.RefreshPreview(sample);
                Pump(100);
                Check(preview.IsAnimationRunning, "A prévia visível também precisa animar o gráfico.");
                previewWindow.Hide();
                Check(!preview.IsAnimationRunning, "Ocultar as configurações deve parar a animação da prévia.");
                Console.WriteLine($"OK: Animação nativa {rate:0.0} FPS; {cpuMs:0} ms de CPU do processo no intervalo de 1,1 s.");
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
            throw new InvalidOperationException("Falha na animação do frametime.", failure);
        }
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    private sealed class PreviewHost : Form
    {
        protected override bool ShowWithoutActivation => true;
    }

    private static void Pump(int milliseconds)
    {
        Stopwatch timer = Stopwatch.StartNew();
        while (timer.ElapsedMilliseconds < milliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(1);
        }
    }
}
