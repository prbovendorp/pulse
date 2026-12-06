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
        return TemperatureHistory.Update(settings.TemperaturePeaks, snapshot) || changed;
    }
}
