using System.Diagnostics;
using Pulso.App;
using Pulso.Contracts;

internal static class NativeHostFixture
{
    // Launch a copy of this test apphost named chrome.exe to exercise the real parent-process binding.
    // Run before opening the updated overlay: the fixture owns the browser telemetry pipe temporarily.
    public static async Task RunAsync(string executable)
    {
        using CancellationTokenSource lifetime = new();
        BrowserTelemetry telemetry = new();
        Task listener = telemetry.ListenAsync(lifetime.Token);
        ProcessStartInfo start = new(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(BrowserNativeHost.Origin);
        using Process host = Process.Start(start)!;

        try
        {
            BrowserVideoSample sample = new() { Version = 1, Focused = true, HasVideo = true, VideoFps = 30 };

            for (int attempt = 0; attempt < 12; attempt++)
            {
                await MessageFraming.WriteAsync(host.StandardInput.BaseStream, sample, lifetime.Token);
                await Task.Delay(400);

                if (telemetry.Get(Environment.ProcessId, DateTimeOffset.UtcNow)?.VideoFps == 30)
                {
                    Console.WriteLine("OK: Executável real em modo Native Messaging recebeu stdin binário e entregou o FPS pelo pipe, vinculado ao navegador pai.");
                    return;
                }

                if (host.HasExited)
                {
                    throw new InvalidOperationException($"Host encerrou com código {host.ExitCode}: {await host.StandardError.ReadToEndAsync()}");
                }
            }

            throw new InvalidOperationException("A mensagem não atravessou o Native Messaging e o pipe local.");
        }
        finally
        {
            host.StandardInput.Close();

            if (!host.WaitForExit(5000))
            {
                host.Kill(entireProcessTree: true);
            }

            lifetime.Cancel();
            await listener;
        }
    }
}
