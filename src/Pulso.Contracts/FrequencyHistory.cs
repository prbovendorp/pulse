namespace Pulso.Contracts;

public sealed record FrequencyPeak(string ComponentName, double Mhz, DateTimeOffset RecordedAt);

public static class FrequencyHistory
{
    public static bool Update(Dictionary<string, FrequencyPeak> records, TelemetrySnapshot snapshot)
    {
        bool changed = Record(records, "cpu:" + snapshot.CpuName, snapshot.CpuName,
            snapshot.CpuClockMhz, snapshot.Timestamp);
        foreach (GpuTelemetry gpu in snapshot.GpuReadings)
        {
            changed |= Record(records, "vram:" + gpu.Id + ":" + gpu.Name, "VRAM — " + gpu.Name, gpu.MemoryClockMhz, snapshot.Timestamp);
            changed |= Record(records, "gpu:" + gpu.Id + ":" + gpu.Name, gpu.Name,
                gpu.ClockMhz, snapshot.Timestamp);
        }
        if (snapshot.GpuReadings.Length == 0 && snapshot.GpuId is not null)
        {
            changed |= Record(records, "gpu:" + snapshot.GpuId + ":" + snapshot.GpuName,
                snapshot.GpuName, snapshot.GpuClockMhz, snapshot.Timestamp);
        }
        return changed;
    }

    public static bool Record(Dictionary<string, FrequencyPeak> records, string key, string componentName,
        double? frequency, DateTimeOffset measuredAt)
    {
        if (!frequency.HasValue || !double.IsFinite(frequency.Value) || frequency <= 0)
        {
            return false;
        }
        if (records.TryGetValue(key, out FrequencyPeak? previous) && previous.Mhz >= frequency.Value)
        {
            return false;
        }
        if (!records.ContainsKey(key) && records.Count >= 128)
        {
            return false;
        }
        records[key] = new FrequencyPeak(componentName, frequency.Value, measuredAt);
        return true;
    }
}
