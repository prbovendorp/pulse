using Pulso.Contracts;

namespace Pulso.App;

internal sealed record OverlayRow(string Label, string Value, Color LabelColor, bool IsFps = false);

internal static class OverlayLayout
{
    private static readonly Color CpuColor = Color.FromArgb(114, 221, 247);
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private static readonly Color GpuColor = Color.FromArgb(157, 232, 176);

    public static OverlayRow[] BuildRows(AppSettings settings, TelemetrySnapshot? data)
    {
        List<OverlayRow> rows =
        [
            new(settings.ShowComponentNames ? AppSettings.DisplayName(settings.CpuDisplayName, CpuName(data?.CpuName)) : "CPU",
                $"{Number(data?.CpuUsagePercent, "0")} %  |  {Number(data?.CpuTemperature, "0")} °C  |  {Number(data?.CpuClockMhz / 1000, "0.00")} GHz", CpuColor),
            new(settings.ShowComponentNames ? AppSettings.DisplayName(settings.RamDisplayName, data?.RamName ?? "RAM") : "RAM",
                $"{Number(data?.RamUsedGb, "0.0")} / {Number(data?.RamTotalGb, "0.#")} GB  |  {MemoryRate(data?.RamConfiguredSpeedsMtps)}", CpuColor)
        ];

        GpuTelemetry[] readings = data?.GpuReadings ?? [];

        if (readings.Length == 0)
        {
            readings = [new GpuTelemetry(data?.GpuId ?? "", data?.GpuName ?? "GPU",
                data?.GpuTemperature, data?.GpuClockMhz, data?.VramUsedGb, data?.VramTotalGb, data?.VramClockMhz,
                data?.GpuUsagePercent)];
        }

        GpuTelemetry[] selected = settings.GpuIds.Length > 0
            ? settings.GpuIds.Select(id => readings.FirstOrDefault(gpu => gpu.Id == id) ??
                new GpuTelemetry(id, data?.Gpus.FirstOrDefault(gpu => gpu.Id == id)?.Name ?? "GPU indisponível",
                    null, null, null, null)).ToArray()
            : [readings.FirstOrDefault(gpu => gpu.Id == data?.GpuId) ?? readings[0]];

        for (int index = 0; index < selected.Length; index++)
        {
            GpuTelemetry gpu = selected[index];
            string suffix = selected.Length > 1 ? $" {index + 1}" : "";
            string label = settings.ShowComponentNames && !string.IsNullOrWhiteSpace(gpu.Name)
                ? AppSettings.DisplayName(settings.GpuDisplayNames.GetValueOrDefault(gpu.Id), gpu.Name) : "GPU" + suffix;
            rows.Add(new OverlayRow(label,
                $"{Number(gpu.UsagePercent, "0")} %  |  {Number(gpu.Temperature, "0")} °C  |  {Number(gpu.ClockMhz, "0")} MHz", GpuColor));
            string memoryLabel = settings.ShowComponentNames
                ? AppSettings.DisplayName(settings.VramDisplayNames.GetValueOrDefault(gpu.Id), "VRAM" + suffix) : "VRAM" + suffix;
            rows.Add(new OverlayRow(memoryLabel,
                $"{Number(gpu.MemoryUsedGb, "0.0")} / {Number(gpu.MemoryTotalGb, "0.#")} GB  |  {Number(gpu.MemoryClockMhz, "0")} MHz", GpuColor));
        }

        rows.Add(new OverlayRow("FPS", data?.Fps >= 0 ? Number(data.Fps, "0") : "—",
            Color.FromArgb(255, 219, 132), true));
        return rows.ToArray();
    }

    private static string MemoryRate(int[]? speeds)
    {
        int[] known = speeds?.Where(speed => speed > 0).Distinct().Order().ToArray() ?? [];
        return (known.Length > 0 ? string.Join("/", known) : "—") + " MT/s";
    }

    private static string CpuName(string? name)
    {
        return string.IsNullOrWhiteSpace(name) || name == "CPU" ? "CPU" : name
            .Replace("Intel(R)", "Intel", StringComparison.OrdinalIgnoreCase)
            .Replace("Core(TM)", "Core", StringComparison.OrdinalIgnoreCase);
    }

    private static string Number(double? number, string format)
    {
        return number.HasValue && double.IsFinite(number.Value) ? number.Value.ToString(format) : "—";
    }
}
