using System.Diagnostics;
using Pulso.Contracts;

namespace Pulso.Service;

internal sealed class SensorSampler : IDisposable
{
    private readonly Func<string?, TelemetrySnapshot> read;
    private readonly CancellationTokenSource lifetime;
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private readonly SemaphoreSlim changed = new(0, 1);
    private readonly Task sampling;
    private TelemetrySnapshot current = new() { CollectorRevision = 6 };
    private readonly Dictionary<string, TemperaturePeak> temperaturePeaks = new();
    private readonly Dictionary<string, FrequencyPeak> frequencyPeaks = new();
    private readonly Dictionary<string, ResourcePeak> powerPeaks = new();
    private readonly Dictionary<string, ResourcePeak> memoryPeaks = new();
    private readonly Dictionary<string, ThermalDetection> thermalDetections = new();
    private readonly Action? refreshHardware;
    private long requestedRefresh;
    private long appliedRefresh;
    private string? preferredGpu;
    private int intervalMs = 2000;
    private long lastRequest = Stopwatch.GetTimestamp();

    public SensorSampler(Func<string?, TelemetrySnapshot> read, CancellationToken cancellationToken, Action? refreshHardware = null)
    {
        this.read = read;
        this.refreshHardware = refreshHardware;
        lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        sampling = Task.Run(SampleAsync);
    }

    public TelemetrySnapshot Current => Volatile.Read(ref current);

    public void Configure(string? gpuId, int requestedIntervalMs, long hardwareRefreshToken = 0)
    {
        int interval = Math.Clamp(requestedIntervalMs, 500, 5000);
        int previousInterval = Interlocked.Exchange(ref intervalMs, interval);
        string? previousGpu = Interlocked.Exchange(ref preferredGpu, gpuId);
        Interlocked.Exchange(ref lastRequest, Stopwatch.GetTimestamp());

        bool refresh = hardwareRefreshToken > 0 && Interlocked.Exchange(ref requestedRefresh, hardwareRefreshToken) != hardwareRefreshToken;
        if ((interval != previousInterval || previousGpu != gpuId || refresh) && changed.CurrentCount == 0)
        {
            changed.Release();
        }
    }

    private async Task SampleAsync()
    {
        CancellationToken token = lifetime.Token;
        while (!token.IsCancellationRequested)
        {
            long started = Stopwatch.GetTimestamp();
            int interval = Volatile.Read(ref intervalMs);
            if (Stopwatch.GetElapsedTime(Interlocked.Read(ref lastRequest)).TotalSeconds < 15)
            {
                try
                {
                    long requested = Interlocked.Read(ref requestedRefresh);
                    if (requested != appliedRefresh)
                    {
                        refreshHardware?.Invoke();
                        appliedRefresh = requested;
                    }
                    TelemetrySnapshot snapshot = read(Volatile.Read(ref preferredGpu)) with
                    {
                        SensorIntervalMs = interval,
                        HardwareRefreshToken = appliedRefresh
                    };
                    TemperatureHistory.Update(temperaturePeaks, snapshot);
                    FrequencyHistory.Update(frequencyPeaks, snapshot);
                    ResourceHistory.Update(powerPeaks, memoryPeaks, thermalDetections, snapshot);
                    snapshot = snapshot with
                    {
                        TemperaturePeaks = new Dictionary<string, TemperaturePeak>(temperaturePeaks),
                        FrequencyPeaks = new Dictionary<string, FrequencyPeak>(frequencyPeaks),
                        PowerPeaks = new Dictionary<string, ResourcePeak>(powerPeaks),
                        MemoryPeaks = new Dictionary<string, ResourcePeak>(memoryPeaks),
                        ThermalDetections = new Dictionary<string, ThermalDetection>(thermalDetections)
                    };
                    Volatile.Write(ref current, snapshot);
                }
                catch (Exception exception)
                {
                    Volatile.Write(ref current, new TelemetrySnapshot
                    {
                        CollectorRevision = 6,
                        SensorIntervalMs = interval,
                        SensorWarning = $"Falha ao atualizar sensores: {exception.Message}"
                    });
                }
            }

            // Count the sensor read time as part of the interval, rather than adding it to every tick.
            int delay = Math.Max(10, interval - (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            await changed.WaitAsync(delay, token);
        }
    }

    public void Dispose()
    {
        lifetime.Cancel();
        try
        {
            sampling.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
        }
        changed.Dispose();
        lifetime.Dispose();
    }
}
