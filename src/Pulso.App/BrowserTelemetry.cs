using System.IO.Pipes;
using System.Text.Json;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class BrowserTelemetry
{
    public const string PipeName = "Pulso.Browser.v1";
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private readonly object gate = new();
    private readonly Dictionary<int, (BrowserVideoSample Sample, DateTimeOffset Received)> samples = new();

    public void Accept(BrowserVideoSample sample, DateTimeOffset now)
    {
        if (sample.Version != 1 || sample.BrowserProcessId <= 0 || sample.NativeHostProcessId <= 0 ||
            (sample.VideoFps.HasValue && (!double.IsFinite(sample.VideoFps.Value) || sample.VideoFps < 0 || sample.VideoFps > 2000)) ||
            sample.FrameTimes is null || sample.FrameTimes.Length > 200 || sample.VideoSource?.Length > 128 ||
            sample.FrameTimes.Any(point => point is null || !double.IsFinite(point.AgeSeconds) || point.AgeSeconds < 0 ||
                point.AgeSeconds > 10 || !double.IsFinite(point.Milliseconds) || point.Milliseconds <= 0 || point.Milliseconds > 10000))
        {
            return;
        }

        lock (gate)
        {
            foreach (int stale in samples.Where(item => now - item.Value.Received > TimeSpan.FromSeconds(3))
                .Select(item => item.Key).ToArray())
            {
                samples.Remove(stale);
            }

            if (samples.Count < 16 || samples.ContainsKey(sample.NativeHostProcessId))
            {
                samples[sample.NativeHostProcessId] = (sample, now);
            }
        }
    }

    public BrowserVideoSample? Get(int rootProcessId, DateTimeOffset now)
    {
        lock (gate)
        {
            var latest = samples.Values.Where(entry => entry.Sample.BrowserProcessId == rootProcessId &&
                    now - entry.Received <= TimeSpan.FromSeconds(2.5) && entry.Sample.Focused)
                .OrderByDescending(entry => entry.Received)
                .Select(entry => ((BrowserVideoSample Sample, DateTimeOffset Received)?)entry).FirstOrDefault();
            if (latest is null)
            {
                return null;
            }
            double elapsed = Math.Max(0, (now - latest.Value.Received).TotalSeconds);
            return latest.Value.Sample with
            {
                FrameTimes = latest.Value.Sample.FrameTimes
                    .Select(point => point with { AgeSeconds = point.AgeSeconds + elapsed })
                    .Where(point => point.AgeSeconds <= 10).ToArray()
            };
        }
    }

    public async Task ListenAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using NamedPipeServerStream pipe = new(PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(cancellationToken);
                using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(1));
                BrowserVideoSample? sample = await MessageFraming.ReadAsync<BrowserVideoSample>(pipe, timeout.Token);

                if (sample is not null)
                {
                    Accept(sample, DateTimeOffset.UtcNow);
                }
            }
            catch (Exception exception) when (exception is IOException or JsonException or OperationCanceledException)
            {
                // A disconnected browser must not stop the local listener.
            }
        }
    }

    public static TelemetrySnapshot Apply(TelemetrySnapshot snapshot, BrowserVideoSample? sample,
        bool isBrowser, bool enabled)
    {
        if (!enabled || !isBrowser)
        {
            return snapshot;
        }

        if (sample?.HasVideo == true)
        {
            return snapshot with
            {
                Fps = sample.Paused ? 0 : sample.VideoFps,
                FrameTimes = sample.Paused || sample.VideoFps is null or <= 0 ? [] : sample.FrameTimes,
                FrameTimeSource = $"video:{sample.BrowserProcessId}:{sample.NativeHostProcessId}:{sample.VideoSource}",
                FpsStatus = sample.Paused ? "FPS do vídeo: pausado" : "FPS do vídeo da aba ativa (quadros enviados ao compositor)"
            };
        }

        return snapshot with
        {
            FpsStatus = sample is null
                ? "FPS de apresentação do navegador; extensão sem leitura recente"
                : "FPS de apresentação do navegador; sem vídeo visível na aba ativa"
        };
    }
}
