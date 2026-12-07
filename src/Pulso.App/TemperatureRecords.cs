using Pulso.Contracts;

namespace Pulso.App;

internal static class TemperatureRecords
{
    public static bool Update(AppSettings settings, TelemetrySnapshot snapshot)
    {
        bool changed = false;
        foreach ((string key, TemperaturePeak peak) in snapshot.TemperaturePeaks)
        {
            changed |= TemperatureHistory.Record(settings.TemperaturePeaks, key, peak.ComponentName,
                peak.Celsius, peak.RecordedAt);
        }
        foreach ((string key, FrequencyPeak peak) in snapshot.FrequencyPeaks)
        {
            changed |= FrequencyHistory.Record(settings.FrequencyPeaks, key, peak.ComponentName, peak.Mhz, peak.RecordedAt);
        }
        foreach ((string key, ResourcePeak peak) in snapshot.PowerPeaks)
        {
            changed |= ResourceHistory.Record(settings.PowerPeaks, key, peak.ComponentName, peak.Value, peak.RecordedAt);
        }
        foreach ((string key, ResourcePeak peak) in snapshot.MemoryPeaks)
        {
            changed |= ResourceHistory.Record(settings.MemoryPeaks, key, peak.ComponentName, peak.Value, peak.RecordedAt);
        }
        foreach ((string key, ThermalDetection detection) in snapshot.ThermalDetections)
        {
            changed |= ResourceHistory.RecordThermal(settings.ThermalDetections, key, detection.ComponentName, true, detection.RecordedAt);
        }
        changed |= ResourceHistory.Update(settings.PowerPeaks, settings.MemoryPeaks, settings.ThermalDetections, snapshot);
        changed |= FrequencyHistory.Update(settings.FrequencyPeaks, snapshot);
        return TemperatureHistory.Update(settings.TemperaturePeaks, snapshot) || changed;
    }
}
