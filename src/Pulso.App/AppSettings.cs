using System.Text.Json;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class AppSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pulso", "settings.json");

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public string OverlayMonitor { get; set; } = "";
    public bool StartMinimized { get; set; }
    public Dictionary<string, FrequencyPeak> FrequencyPeaks { get; set; } = new();
    public Dictionary<string, ResourcePeak> PowerPeaks { get; set; } = new();
    public Dictionary<string, ResourcePeak> MemoryPeaks { get; set; } = new();
    public Dictionary<string, ThermalDetection> ThermalDetections { get; set; } = new();
    public int MarginX { get; set; } = 16;
    public int MarginY { get; set; } = 16;
    public int FontSize { get; set; } = 13;
    public string FontFamily { get; set; } = "Bahnschrift";
    public int BackgroundOpacity { get; set; } = 55;
    public int UpdateIntervalMs { get; set; } = 2000;
    public int OverlayScalePercent { get; set; } = 100;
    public string OverlayTitle { get; set; } = "";
    public bool ShowComponentNames { get; set; }
    public bool HideOnMouseOver { get; set; } = true;
    public bool ShowFrameTime { get; set; } = true;
    public Dictionary<string, TemperaturePeak> TemperaturePeaks { get; set; } = new();
    public string[] GpuIds { get; set; } = [];
    public string CpuDisplayName { get; set; } = "";
    public string RamDisplayName { get; set; } = "";
    public Dictionary<string, string> GpuDisplayNames { get; set; } = new();
    public Dictionary<string, string> VramDisplayNames { get; set; } = new();

    public static string[] FontOptions { get; } =
    [
        "Segoe UI",
        "Segoe UI Variable Text",
        "Bahnschrift",
        "Calibri",
        "Cascadia Code"
    ];
    public bool OverlayVisible { get; set; } = true;
    public bool FpsEnabled { get; set; } = true;
    public string? GpuId { get; set; }

    public static AppSettings Load(string? filePath = null)
    {
        try
        {
            AppSettings settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath ?? FilePath)) ?? new();
            settings.MarginX = Math.Clamp(settings.MarginX, 0, 400);
            settings.MarginY = Math.Clamp(settings.MarginY, 0, 400);
            settings.FontSize = Math.Clamp(settings.FontSize, 9, 28);
            settings.BackgroundOpacity = Math.Clamp(settings.BackgroundOpacity, 20, 85);
            settings.UpdateIntervalMs = Math.Clamp(settings.UpdateIntervalMs, 500, 5000);
            settings.OverlayScalePercent = Math.Clamp(settings.OverlayScalePercent, 50, 200);
            settings.OverlayTitle = CleanTitle(settings.OverlayTitle);
            settings.GpuIds ??= [];
            settings.CpuDisplayName = CleanTitle(settings.CpuDisplayName);
            settings.RamDisplayName = CleanTitle(settings.RamDisplayName);
            settings.GpuDisplayNames ??= new();
            settings.VramDisplayNames ??= new();
            settings.TemperaturePeaks ??= new();
            settings.FrequencyPeaks ??= new();
            settings.PowerPeaks ??= new();
            settings.MemoryPeaks ??= new();
            settings.ThermalDetections ??= new();

            if (settings.GpuIds.Length == 0 && !string.IsNullOrWhiteSpace(settings.GpuId))
            {
                settings.GpuIds = [settings.GpuId];
            }

            if (!FontOptions.Contains(settings.FontFamily))
            {
                settings.FontFamily = "Bahnschrift";
            }
            return settings;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public static string CleanTitle(string? title)
    {
        return new string((title ?? "").Where(character => !char.IsControl(character)).Take(80).ToArray()).Trim();
    }

    public void RestoreComponentNames()
    {
        CpuDisplayName = "";
        RamDisplayName = "";
        GpuDisplayNames.Clear();
        VramDisplayNames.Clear();
    }

    public static string DisplayName(string? customName, string detectedName)
    {
        string name = CleanTitle(customName);
        return name.Length > 0 ? name : detectedName;
    }

    public void Save(string? filePath = null)
    {
        string target = Path.GetFullPath(filePath ?? FilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        string temporaryPath = target + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporaryPath, target, overwrite: true);
    }
}
