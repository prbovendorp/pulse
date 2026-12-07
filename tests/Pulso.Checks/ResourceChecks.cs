using System.Text.Json;
using Pulso.App;
using Pulso.Contracts;
using Pulso.Service;

internal static class ResourceChecks
{
    public static void Run()
    {
        DateTimeOffset first = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        TelemetrySnapshot sample = new()
        {
            Timestamp = first,
            CpuName = "CPU teste",
            CpuPowerWatts = 45,
            CpuThermalThrottling = null,
            RamName = "RAM teste",
            RamUsedGb = 12,
            GpuReadings =
            [
                new("dedicated", "GPU dedicada", 80, 1800, 4, 8, PowerWatts: 125, ThermalThrottling: true),
                new("integrated", "GPU integrada", 50, 900, null, null, PowerWatts: null, ThermalThrottling: null)
            ]
        };
        AppSettings settings = new();
        Check(TemperatureRecords.Update(settings, sample), "Primeiras medições devem iniciar os recordes.");
        Check(settings.PowerPeaks["cpu:CPU teste"].Value == 45 &&
            settings.PowerPeaks["gpu:dedicated:GPU dedicada"].Value == 125 &&
            !settings.PowerPeaks.ContainsKey("gpu:integrated:GPU integrada"), "Consumo deve ser isolado por componente.");
        Check(settings.MemoryPeaks["ram:RAM teste"].Value == 12 &&
            settings.MemoryPeaks["vram:dedicated:GPU dedicada"].Value == 4 &&
            !settings.MemoryPeaks.ContainsKey("vram:integrated:GPU integrada"), "RAM/VRAM ausentes não podem copiar valores de outra GPU.");
        Check(!TemperatureRecords.Update(settings, sample with { Timestamp = first.AddMinutes(1) }),
            "Empate não deve alterar horários ou salvar novamente um sinal térmico ativo.");
        Check(settings.ThermalDetections["gpu:dedicated:GPU dedicada"].RecordedAt == first &&
            !settings.ThermalDetections.ContainsKey("cpu:CPU teste"), "Apenas sinal explícito positivo deve ser registrado.");
        TelemetrySnapshot lower = sample with
        {
            Timestamp = first.AddMinutes(2),
            CpuPowerWatts = 20,
            RamUsedGb = 8,
            GpuReadings = [sample.GpuReadings[0] with { PowerWatts = 100, MemoryUsedGb = 2, ThermalThrottling = false }]
        };
        Check(!TemperatureRecords.Update(settings, lower), "Queda dos valores não deve apagar máximas ou detecção térmica.");
        Check(TemperatureRecords.Update(settings, lower with { CpuPowerWatts = 55, RamUsedGb = 15 }),
            "Novos picos devem atualizar consumo e memória.");
        Check(settings.PowerPeaks["cpu:CPU teste"].RecordedAt == lower.Timestamp &&
            settings.MemoryPeaks["ram:RAM teste"].RecordedAt == lower.Timestamp, "Picos precisam manter o instante da leitura.");
        Dictionary<string, ResourcePeak> invalid = new();
        foreach (double? value in new double?[] { null, double.NaN, double.PositiveInfinity, -1 })
        {
            Check(!ResourceHistory.Record(invalid, "test", "Teste", value, first), "Leitura inválida deve ser ignorada.");
        }
        Check(ResourceHistory.Record(invalid, "test", "Teste", 0, first), "Zero medido é válido e difere de sensor ausente.");
        Check(NvidiaThermalStatus.Decode(0, 1) == true && NvidiaThermalStatus.Decode(0, 3) == true &&
            NvidiaThermalStatus.Decode(0, 2) == false && NvidiaThermalStatus.Decode(0, 0) == false &&
            NvidiaThermalStatus.Decode(-1, 1) is null, "Limite de potência e falha do driver não podem virar proteção térmica.");
        TelemetrySnapshot oldCollector = JsonSerializer.Deserialize<TelemetrySnapshot>("{\"Version\":1,\"CollectorRevision\":4}")!;
        Check(oldCollector.CpuPowerWatts is null && oldCollector.CpuThermalThrottling is null && oldCollector.PowerPeaks.Count == 0,
            "Coletor antigo deve manter novas leituras indisponíveis.");
        settings.CpuDisplayName = "Meu processador";
        settings.RamDisplayName = "Minha memória";
        settings.GpuDisplayNames["dedicated"] = "Minha placa";
        settings.VramDisplayNames["dedicated"] = "Minha VRAM";
        ResourceRecordRow[] rows = ResourceRecordsView.BuildRows(settings, sample);
        Check(rows.Any(row => row.Component.StartsWith("Meu processador") && row.Maximum.EndsWith(" W")) &&
            rows.Any(row => row.Component.StartsWith("Minha VRAM") && row.Maximum.EndsWith(" GB")) &&
            rows.Any(row => row.Component.StartsWith("GPU integrada") && row.Maximum == "— W"),
            "Configurações devem respeitar apelidos, unidades e sensores ausentes.");
        string thermalText = ResourceRecordsView.BuildThermalText(settings, lower);
        Check(thermalText.Contains("Não sinalizada nesta leitura") && thermalText.Contains("Primeiro sinal registrado") &&
            thermalText.Contains("— (leitura indisponível)"), "Estado atual não pode ser confundido com detecção histórica.");
        string path = Path.GetFullPath("artifacts/resource-records-test.json");
        settings.Save(path);
        AppSettings restored = AppSettings.Load(path);
        Check(restored.PowerPeaks["cpu:CPU teste"].Value == 55 && restored.MemoryPeaks["ram:RAM teste"].Value == 15 &&
            restored.ThermalDetections["gpu:dedicated:GPU dedicada"].RecordedAt == first,
            "Consumo, memória e primeiro sinal térmico devem sobreviver à reabertura.");
        VerifySampler(first);
        Console.WriteLine("OK: Máximas de consumo e memória, sinal térmico explícito, persistência, ausência de sensores e isolamento de GPUs.");
    }

    private static void VerifySampler(DateTimeOffset first)
    {
        int samples = 0;
        using SensorSampler sampler = new(_ =>
        {
            int sequence = Interlocked.Increment(ref samples);
            return new TelemetrySnapshot
            {
                CpuName = "CPU retida",
                Timestamp = first.AddSeconds(sequence),
                CpuPowerWatts = sequence == 2 ? 90 : 30,
                RamUsedGb = sequence == 2 ? 20 : 10,
                CpuThermalThrottling = sequence == 2
            };
        }, CancellationToken.None);
        sampler.Configure(null, 500);
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while ((samples < 3 || sampler.Current.CpuPowerWatts != 30) && DateTimeOffset.UtcNow < deadline)
        {
            Thread.Sleep(25);
        }
        AppSettings delayed = new();
        TemperatureRecords.Update(delayed, sampler.Current);
        Check(delayed.PowerPeaks["cpu:CPU retida"].Value == 90 && delayed.MemoryPeaks["ram:RAM"].Value == 20 &&
            delayed.ThermalDetections["cpu:CPU retida"].RecordedAt == first.AddSeconds(2) &&
            sampler.Current.CpuThermalThrottling == false,
            "Coletor deve reter picos e sinal transitório para uma interface minimizada que consulta depois.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
