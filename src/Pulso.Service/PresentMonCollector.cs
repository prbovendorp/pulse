using System.Diagnostics;
using System.Globalization;

namespace Pulso.Service;

internal sealed class PresentMonCollector : IDisposable
{
    private readonly object gate = new();
    private readonly FrameWindow frames = new();
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private Process? process;
    private DateTimeOffset retryAfter;
    private string status = "FPS desativado";
    private readonly string sessionName = $"Pulso.Frames.{Environment.ProcessId}";

    public (double? Fps, string Status) Read(int foregroundProcessId, bool enabled, bool graphEnabled = false)
    {
        lock (gate)
        {
            frames.SelectProcess(foregroundProcessId);
            frames.GraphEnabled = graphEnabled;

            if (!enabled)
            {
                Stop();
                return (null, "FPS desativado");
            }

            if (process is null || process.HasExited)
            {
                if (DateTimeOffset.UtcNow >= retryAfter)
                {
                    Start();
                }

                return (null, status);
            }

            double? fps = frames.Read();
            return (fps, fps.HasValue ? "FPS de apresentação do processo em primeiro plano" : "Sem quadros do processo em primeiro plano");
        }
    }

    public (Pulso.Contracts.FrameTimePoint[] Points, string Source) ReadFrameTimes()
    {
        lock (gate)
        {
            return frames.ReadFrameTimes();
        }
    }

    private void Start()
    {
        process?.Dispose();
        process = null;
        retryAfter = DateTimeOffset.UtcNow.AddSeconds(30);
        string executable = Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");

        if (!File.Exists(executable))
        {
            status = "PresentMon não encontrado";
            return;
        }

        ProcessStartInfo start = new(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = AppContext.BaseDirectory
        };

        foreach (string argument in new[]
        {
            "--output_stdout", "--no_console_stats", "--v1_metrics",
            "--no_track_gpu", "--no_track_input", "--no_track_display",
            "--session_name", sessionName
        })
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            process = Process.Start(start);
            status = "Iniciando captura de FPS";

            if (process is not null)
            {
                _ = ConsumeOutputAsync(process);
                _ = process.StandardError.ReadToEndAsync();
            }
        }
        catch (Exception exception)
        {
            status = $"FPS indisponível: {exception.Message}";
        }
    }

    private async Task ConsumeOutputAsync(Process capturedProcess)
    {
        int pidColumn = -1;
        int chainColumn = -1;
        int timeColumn = -1;

        try
        {
            while (await capturedProcess.StandardOutput.ReadLineAsync() is { } line)
            {
                string[] columns = line.Split(',');

                if (line.StartsWith("Application,", StringComparison.Ordinal))
                {
                    pidColumn = Array.IndexOf(columns, "ProcessID");
                    chainColumn = Array.IndexOf(columns, "SwapChainAddress");
                    timeColumn = Array.IndexOf(columns, "TimeInSeconds");
                    continue;
                }

                int maximumColumn = Math.Max(pidColumn, Math.Max(chainColumn, timeColumn));

                if (pidColumn < 0 || chainColumn < 0 || timeColumn < 0 || columns.Length <= maximumColumn)
                {
                    continue;
                }

                if (int.TryParse(columns[pidColumn], out int pid) &&
                    double.TryParse(columns[timeColumn], CultureInfo.InvariantCulture, out double timestamp))
                {
                    lock (gate)
                    {
                        frames.Add(pid, columns[chainColumn], timestamp);
                    }
                }
            }

            lock (gate)
            {
                status = "Captura de FPS encerrada; confira os privilégios do serviço";
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The reader is interrupted when the collector is stopped.
        }
    }

    public void Stop()
    {
        lock (gate)
        {
            frames.SelectProcess(0);
        }
        // PresentMon owns a unique ETW session. Ask that session to terminate cleanly.
        if (process is not null)
        {
            try
            {
                if (!process.HasExited)
                {
                    ProcessStartInfo stop = new(Path.Combine(AppContext.BaseDirectory, "PresentMon.exe"))
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    stop.ArgumentList.Add("--session_name");
                    stop.ArgumentList.Add(sessionName);
                    stop.ArgumentList.Add("--terminate_existing_session");
                    using Process? terminator = Process.Start(stop);
                    terminator?.WaitForExit(2000);

                    if (!process.WaitForExit(2000))
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
            }
            catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                status = "Não foi possível encerrar a captura de FPS";
            }

            process.Dispose();
            process = null;
        }
    }

    public void Dispose() => Stop();
}
