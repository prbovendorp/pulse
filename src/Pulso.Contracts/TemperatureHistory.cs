namespace Pulso.Contracts;

public sealed record TemperaturePeak(string ComponentName, double Celsius, DateTimeOffset RecordedAt);

public static class TemperatureHistory
{
    public static bool Update(Dictionary<string, TemperaturePeak> records, TelemetrySnapshot snapshot)
    {
        bool changed = Record(records, "cpu:" + snapshot.CpuName, snapshot.CpuName,
            snapshot.CpuTemperature, snapshot.Timestamp);
        foreach (GpuTelemetry gpu in snapshot.GpuReadings)
        {
            changed |= Record(records, "gpu:" + gpu.Id + ":" + gpu.Name, gpu.Name,
                gpu.Temperature, snapshot.Timestamp);
        }
        if (snapshot.GpuReadings.Length == 0 && snapshot.GpuId is not null)
        {
            changed |= Record(records, "gpu:" + snapshot.GpuId + ":" + snapshot.GpuName,
                snapshot.GpuName, snapshot.GpuTemperature, snapshot.Timestamp);
        }
        return changed;
    }

    public static bool Record(Dictionary<string, TemperaturePeak> records, string key, string componentName,
        double? temperature, DateTimeOffset measuredAt)
    {
        if (!temperature.HasValue || !double.IsFinite(temperature.Value) || temperature < -100 || temperature > 250)
        {
            return false;
        }
        if (records.TryGetValue(key, out TemperaturePeak? previous) && previous.Celsius >= temperature.Value)
        {
            return false;
        }
        if (!records.ContainsKey(key) && records.Count >= 128)
        {
            return false;
        }
        records[key] = new TemperaturePeak(componentName, temperature.Value, measuredAt);
        return true;
    }
}
