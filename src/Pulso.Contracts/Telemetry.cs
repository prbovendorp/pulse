namespace Pulso.Contracts;

public static class Protocol
{
    public const string PipeName = "Pulso.Telemetry.v1";
    public const string ServiceName = "PulsoCollector";
    public const int Version = 1;
}

public sealed record TelemetryRequest(
    int Version,
    int ForegroundProcessId,
    bool FpsEnabled,
    string? GpuId,
    int SensorIntervalMs = 2000,
    long HardwareRefreshToken = 0,
    bool FrameTimeEnabled = false);

public sealed record GpuDevice(string Id, string Name);

public sealed record GpuTelemetry(string Id, string Name, double? Temperature,
    double? ClockMhz, double? MemoryUsedGb, double? MemoryTotalGb, double? MemoryClockMhz = null,
    double? UsagePercent = null, double? PowerWatts = null, bool? ThermalThrottling = null);

public sealed record FrameTimePoint(double AgeSeconds, double Milliseconds);

public sealed record TelemetrySnapshot
{
    public int Version { get; init; } = Protocol.Version;
    public int CollectorRevision { get; init; }
    public int SensorIntervalMs { get; init; } = 2000;
    public long HardwareRefreshToken { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string CpuName { get; init; } = "CPU";
    public double? CpuTemperature { get; init; }
    public double? CpuClockMhz { get; init; }
    public double? CpuUsagePercent { get; init; }
    public Dictionary<string, TemperaturePeak> TemperaturePeaks { get; init; } = new();
    public Dictionary<string, FrequencyPeak> FrequencyPeaks { get; init; } = new();
    public double? CpuPowerWatts { get; init; }
    public bool? CpuThermalThrottling { get; init; }
    public double? GpuPowerWatts { get; init; }
    public bool? GpuThermalThrottling { get; init; }
    public Dictionary<string, ResourcePeak> PowerPeaks { get; init; } = new();
    public Dictionary<string, ResourcePeak> MemoryPeaks { get; init; } = new();
    public Dictionary<string, ThermalDetection> ThermalDetections { get; init; } = new();
    public string CpuClockSource { get; init; } = "Média dos clocks dos núcleos disponíveis";
    public double? RamUsedGb { get; init; }
    public double? RamTotalGb { get; init; }
    public string RamName { get; init; } = "RAM";
    public int[] RamConfiguredSpeedsMtps { get; init; } = [];
    public string GpuName { get; init; } = "GPU";
    public string? GpuId { get; init; }
    public double? GpuTemperature { get; init; }
    public double? GpuClockMhz { get; init; }
    public double? GpuUsagePercent { get; init; }
    public double? VramUsedGb { get; init; }
    public double? VramTotalGb { get; init; }
    public double? VramClockMhz { get; init; }
    public GpuDevice[] Gpus { get; init; } = [];
    public GpuTelemetry[] GpuReadings { get; init; } = [];
    public int ForegroundProcessId { get; init; }
    public double? Fps { get; init; }
    public FrameTimePoint[] FrameTimes { get; init; } = [];
    public string FrameTimeSource { get; init; } = "";
    public string FpsStatus { get; init; } = "Aguardando quadros";
    public string? SensorWarning { get; init; }
}
