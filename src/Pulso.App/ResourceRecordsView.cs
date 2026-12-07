using Pulso.Contracts;

namespace Pulso.App;

internal sealed record ResourceRecordRow(string Component, string Maximum, string RecordedAt);

internal static class ResourceRecordsView
{
    public static ResourceRecordRow[] BuildRows(AppSettings settings, TelemetrySnapshot? snapshot)
    {
        Dictionary<string, string> powerComponents = settings.PowerPeaks.ToDictionary(item => item.Key, item => item.Value.ComponentName);
        Dictionary<string, string> memoryComponents = settings.MemoryPeaks.ToDictionary(item => item.Key, item => item.Value.ComponentName);
        if (snapshot is not null)
        {
            powerComponents["cpu:" + snapshot.CpuName] = snapshot.CpuName;
            memoryComponents["ram:" + snapshot.RamName] = snapshot.RamName;
            foreach (GpuTelemetry gpu in Gpus(snapshot))
            {
                powerComponents["gpu:" + gpu.Id + ":" + gpu.Name] = gpu.Name;
                memoryComponents["vram:" + gpu.Id + ":" + gpu.Name] = "VRAM — " + gpu.Name;
            }
        }
        List<ResourceRecordRow> rows = new();
        AddRows(rows, settings, powerComponents, settings.PowerPeaks, "consumo", "W");
        AddRows(rows, settings, memoryComponents, settings.MemoryPeaks, "uso de memória", "GB");
        return rows.ToArray();
    }

    private static void AddRows(List<ResourceRecordRow> rows, AppSettings settings,
        Dictionary<string, string> components, Dictionary<string, ResourcePeak> records, string metric, string unit)
    {
        foreach ((string key, string name) in components)
        {
            bool available = records.TryGetValue(key, out ResourcePeak? peak);
            rows.Add(new ResourceRecordRow(DisplayName(settings, key, name) + " · " + metric,
                available ? $"{peak!.Value:0.00} {unit}" : "— " + unit,
                available ? FormatTime(peak!.RecordedAt) : "—"));
        }
    }

    public static string BuildThermalText(AppSettings settings, TelemetrySnapshot? snapshot)
    {
        Dictionary<string, (string Name, bool? State)> components = new();
        if (snapshot is not null)
        {
            components["cpu:" + snapshot.CpuName] = (snapshot.CpuName, snapshot.CpuThermalThrottling);
            foreach (GpuTelemetry gpu in Gpus(snapshot))
            {
                components["gpu:" + gpu.Id + ":" + gpu.Name] = (gpu.Name, gpu.ThermalThrottling);
            }
        }
        foreach ((string key, ThermalDetection detection) in settings.ThermalDetections)
        {
            components.TryAdd(key, (detection.ComponentName, null));
        }
        if (components.Count == 0)
        {
            return "Aguardando leituras · —";
        }
        List<string> lines = new();
        foreach ((string key, (string name, bool? state)) in components)
        {
            string status = state switch
            {
                true => "Sinalizada nesta leitura",
                false => "Não sinalizada nesta leitura",
                null => "— (leitura indisponível)"
            };
            string text = DisplayName(settings, key, name) + ": " + status;
            if (settings.ThermalDetections.TryGetValue(key, out ThermalDetection? detection))
            {
                text += "\nPrimeiro sinal registrado: " + detection.RecordedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");
            }
            lines.Add(text);
        }
        return string.Join("\n\n", lines);
    }

    private static IEnumerable<GpuTelemetry> Gpus(TelemetrySnapshot snapshot)
    {
        if (snapshot.GpuReadings.Length > 0)
        {
            return snapshot.GpuReadings;
        }
        return snapshot.GpuId is null ? [] :
            [new GpuTelemetry(snapshot.GpuId, snapshot.GpuName, snapshot.GpuTemperature, snapshot.GpuClockMhz,
                snapshot.VramUsedGb, snapshot.VramTotalGb, PowerWatts: snapshot.GpuPowerWatts,
                ThermalThrottling: snapshot.GpuThermalThrottling)];
    }

    private static string DisplayName(AppSettings settings, string key, string name)
    {
        if (key.StartsWith("cpu:", StringComparison.Ordinal))
        {
            return AppSettings.DisplayName(settings.CpuDisplayName, name);
        }
        if (key.StartsWith("ram:", StringComparison.Ordinal))
        {
            return AppSettings.DisplayName(settings.RamDisplayName, name);
        }
        bool vram = key.StartsWith("vram:", StringComparison.Ordinal);
        Dictionary<string, string> names = vram ? settings.VramDisplayNames : settings.GpuDisplayNames;
        string prefix = vram ? "vram:" : "gpu:";
        string? customName = names.FirstOrDefault(item => key.StartsWith(prefix + item.Key + ":", StringComparison.Ordinal)).Value;
        return AppSettings.DisplayName(customName, name);
    }

    private static string FormatTime(DateTimeOffset timestamp) => timestamp.ToLocalTime().ToString("dd/MM/yyyy\nHH:mm:ss");
}
