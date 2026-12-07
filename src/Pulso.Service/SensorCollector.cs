using System.Runtime.InteropServices;
using LibreHardwareMonitor.Hardware;
using Pulso.Contracts;

namespace Pulso.Service;

internal sealed class SensorCollector : IDisposable
{
    private readonly Computer computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true
    };

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private string? initializationWarning;
    private NvidiaThermalStatus? nvidiaThermal;
    private RamInventory ram = new("RAM", []);

    public SensorCollector()
    {
        try
        {
            computer.Open();
            RefreshThermalReader();
            ram = RamInventory.Read();
        }
        catch (Exception exception)
        {
            initializationWarning = $"Falha ao abrir sensores: {exception.Message}";
        }
    }

    public TelemetrySnapshot Read(string? preferredGpuId)
    {
        string? warning = initializationWarning;

        if (!LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled)
        {
            warning ??= "Driver PawnIO ausente. Configure o coletor para instalar o acesso aos sensores de CPU.";
        }

        foreach (IHardware hardware in computer.Hardware)
        {
            try
            {
                UpdateHardware(hardware);
            }
            catch (Exception exception)
            {
                warning = $"Sensor indisponível em {hardware.Name}: {exception.Message}";
            }
        }

        IHardware? cpu = computer.Hardware.FirstOrDefault(item => item.HardwareType == HardwareType.Cpu);
        IHardware[] gpus = computer.Hardware.Where(item => item.HardwareType is
            HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel).ToArray();

        // Prefer a dedicated GPU, while allowing the user to select another adapter.
        IHardware? gpu = gpus.FirstOrDefault(item => item.Identifier.ToString() == preferredGpuId)
            ?? gpus.FirstOrDefault(item => item.HardwareType != HardwareType.GpuIntel)
            ?? gpus.FirstOrDefault();

        double? temperature = Find(cpu, SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)");
        temperature ??= Maximum(cpu, SensorType.Temperature);

        double[] clocks = cpu?.Sensors
            .Where(sensor => sensor.SensorType == SensorType.Clock &&
                sensor.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) && sensor.Value > 0)
            .Select(sensor => (double)sensor.Value!.Value).ToArray() ?? [];

        MemoryStatus memory = new() { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        bool hasMemory = GlobalMemoryStatusEx(ref memory);

        return new TelemetrySnapshot
        {
            CollectorRevision = 6,
            CpuName = cpu?.Name ?? "CPU",
            CpuTemperature = temperature,
            CpuClockMhz = clocks.Length > 0 ? clocks.Average() : null,
            CpuPowerWatts = Positive(Find(cpu, SensorType.Power, "CPU Package", "Package")),
            CpuThermalThrottling = ReadThermalSensor(cpu),
            CpuUsagePercent = Percentage(Find(cpu, SensorType.Load, "CPU Total")),
            RamUsedGb = hasMemory ? ToGb(memory.TotalPhysical - memory.AvailablePhysical) : null,
            RamTotalGb = hasMemory ? ToGb(memory.TotalPhysical) : null,
            RamName = ram.Name,
            RamConfiguredSpeedsMtps = ram.ConfiguredSpeedsMtps,
            GpuName = gpu?.Name ?? "GPU indisponível",
            GpuId = gpu?.Identifier.ToString(),
            GpuTemperature = Find(gpu, SensorType.Temperature, "GPU Core"),
            GpuClockMhz = Find(gpu, SensorType.Clock, "GPU Core"),
            GpuUsagePercent = GpuUsage(gpu),
            GpuPowerWatts = GpuPower(gpu),
            GpuThermalThrottling = GpuThermal(gpu),
            VramUsedGb = MegabytesToGb(Find(gpu, SensorType.SmallData, "GPU Memory Used")),
            VramTotalGb = MegabytesToGb(Find(gpu, SensorType.SmallData, "GPU Memory Total")),
            VramClockMhz = Find(gpu, SensorType.Clock, "GPU Memory"),
            Gpus = gpus.Select(item => new GpuDevice(item.Identifier.ToString(), item.Name)).ToArray(),
            GpuReadings = gpus.Select(item => new GpuTelemetry(item.Identifier.ToString(), item.Name,
                Find(item, SensorType.Temperature, "GPU Core"),
                Find(item, SensorType.Clock, "GPU Core"),
                MegabytesToGb(Find(item, SensorType.SmallData, "GPU Memory Used")),
                MegabytesToGb(Find(item, SensorType.SmallData, "GPU Memory Total")),
                Find(item, SensorType.Clock, "GPU Memory"),
                GpuUsage(item), GpuPower(item), GpuThermal(item))).ToArray(),
            SensorWarning = warning
        };
    }

    public void RefreshHardware()
    {
        computer.Reset();
        RefreshThermalReader();
        ram = RamInventory.Read();
    }

    private static void UpdateHardware(IHardware hardware)
    {
        hardware.Update();

        foreach (IHardware child in hardware.SubHardware)
        {
            UpdateHardware(child);
        }
    }

    private static double? Find(IHardware? hardware, SensorType type, params string[] names)
    {
        foreach (string name in names)
        {
            float? value = hardware?.Sensors.FirstOrDefault(sensor =>
                sensor.SensorType == type && sensor.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

            if (value.HasValue && float.IsFinite(value.Value))
            {
                return value.Value;
            }
        }

        return null;
    }

    private static double? Maximum(IHardware? hardware, SensorType type)
    {
        return hardware?.Sensors.Where(sensor => sensor.SensorType == type &&
                sensor.Value.HasValue && float.IsFinite(sensor.Value.Value))
            .Select(sensor => (double?)sensor.Value).Max();
    }

    private void RefreshThermalReader()
    {
        nvidiaThermal?.Dispose();
        nvidiaThermal = computer.Hardware.Any(item => item.HardwareType == HardwareType.GpuNvidia)
            ? new NvidiaThermalStatus() : null;
    }

    private bool? GpuThermal(IHardware? gpu)
    {
        if (gpu is null)
        {
            return null;
        }
        return ReadThermalSensor(gpu) ?? nvidiaThermal?.Read(gpu.Identifier.ToString());
    }

    private static bool? ReadThermalSensor(IHardware? hardware)
    {
        // Only explicit binary indicators qualify. Temperature and clock changes are not evidence.
        double? value = Find(hardware, SensorType.Factor, "Thermal Throttling", "Core Thermal Throttling", "Package Thermal Throttling");
        return value == 1 ? true : value == 0 ? false : null;
    }

    private static double? GpuPower(IHardware? gpu)
    {
        // Use package/board power only, without summing rails or substituting core-only power.
        return NonNegative(Find(gpu, SensorType.Power, "GPU Package", "GPU Board Power", "GPU Total"));
    }

    // A running CPU package cannot consume zero watts. Some unavailable MSR readers return zero.
    private static double? Positive(double? value) => value > 0 ? value : null;
    private static double? NonNegative(double? value) => value >= 0 ? value : null;
    private static double ToGb(ulong bytes) => bytes / 1073741824.0;
    private static double? GpuUsage(IHardware? gpu)
    {
        return gpu is null ? null : GpuLoadSelection.Read(gpu.Sensors
            .Where(sensor => sensor.SensorType == SensorType.Load)
            .Select(sensor => (sensor.Name, (double?)sensor.Value)));
    }

    private static double? Percentage(double? value) => value is >= 0 and <= 100 ? value : null;
    private static double? MegabytesToGb(double? megabytes) => megabytes / 1024.0;

    public void Dispose()
    {
        nvidiaThermal?.Dispose();
        computer.Close();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
