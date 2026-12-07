namespace Pulso.Contracts;

public sealed record ResourcePeak(string ComponentName, double Value, DateTimeOffset RecordedAt);
public sealed record ThermalDetection(string ComponentName, DateTimeOffset RecordedAt);

public static class ResourceHistory
{
    public static bool Update(Dictionary<string, ResourcePeak> powerPeaks,
        Dictionary<string, ResourcePeak> memoryPeaks, Dictionary<string, ThermalDetection> thermalDetections,
        TelemetrySnapshot snapshot)
    {
        string cpuKey = "cpu:" + snapshot.CpuName;
        bool changed = Record(powerPeaks, cpuKey, snapshot.CpuName, snapshot.CpuPowerWatts, snapshot.Timestamp);
        changed |= Record(memoryPeaks, "ram:" + snapshot.RamName, snapshot.RamName, snapshot.RamUsedGb, snapshot.Timestamp);
        changed |= RecordThermal(thermalDetections, cpuKey, snapshot.CpuName, snapshot.CpuThermalThrottling, snapshot.Timestamp);
        foreach (GpuTelemetry gpu in snapshot.GpuReadings)
        {
            changed |= RecordGpu(powerPeaks, memoryPeaks, thermalDetections, gpu, snapshot.Timestamp);
        }
        if (snapshot.GpuReadings.Length == 0 && snapshot.GpuId is not null)
        {
            GpuTelemetry gpu = new(snapshot.GpuId, snapshot.GpuName, snapshot.GpuTemperature,
                snapshot.GpuClockMhz, snapshot.VramUsedGb, snapshot.VramTotalGb,
                PowerWatts: snapshot.GpuPowerWatts, ThermalThrottling: snapshot.GpuThermalThrottling);
            changed |= RecordGpu(powerPeaks, memoryPeaks, thermalDetections, gpu, snapshot.Timestamp);
        }
        return changed;
    }

    private static bool RecordGpu(Dictionary<string, ResourcePeak> powerPeaks,
        Dictionary<string, ResourcePeak> memoryPeaks, Dictionary<string, ThermalDetection> thermalDetections,
        GpuTelemetry gpu, DateTimeOffset timestamp)
    {
        string gpuKey = "gpu:" + gpu.Id + ":" + gpu.Name;
        bool changed = Record(powerPeaks, gpuKey, gpu.Name, gpu.PowerWatts, timestamp);
        changed |= Record(memoryPeaks, "vram:" + gpu.Id + ":" + gpu.Name,
            "VRAM — " + gpu.Name, gpu.MemoryUsedGb, timestamp);
        changed |= RecordThermal(thermalDetections, gpuKey, gpu.Name, gpu.ThermalThrottling, timestamp);
        return changed;
    }

    public static bool Record(Dictionary<string, ResourcePeak> records, string key, string name,
        double? value, DateTimeOffset timestamp)
    {
        if (!value.HasValue || !double.IsFinite(value.Value) || value < 0 ||
            (records.TryGetValue(key, out ResourcePeak? previous) && previous.Value >= value.Value) ||
            (!records.ContainsKey(key) && records.Count >= 128))
        {
            return false;
        }
        records[key] = new ResourcePeak(name, value.Value, timestamp);
        return true;
    }

    public static bool RecordThermal(Dictionary<string, ThermalDetection> records, string key,
        string name, bool? detected, DateTimeOffset timestamp)
    {
        if (detected != true || records.ContainsKey(key) || records.Count >= 128)
        {
            return false;
        }
        // Store the first explicit detection only, rather than writing each active sample to disk.
        records[key] = new ThermalDetection(name, timestamp);
        return true;
    }
}
