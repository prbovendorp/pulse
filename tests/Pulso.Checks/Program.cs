using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Pulso.Contracts;
using Pulso.Service;

if (args.Length == 2 && args[0] == "--native-host-fixture")
{
    await NativeHostFixture.RunAsync(args[1]);
    return;
}

int assertions = 0;
Application.EnableVisualStyles();
if (args.Contains("--animation-only"))
{
    AnimationChecks.Run();
    return;
}

void Check(bool condition, string description)
{
    if (!condition)
    {
        throw new InvalidOperationException(description);
    }

    assertions++;
    Console.WriteLine($"OK: {description}");
}

FrameWindow frames = new();
frames.SelectProcess(42);
Check(frames.Read() is null, "Sem quadros não produz FPS fictício");

for (int index = 0; index <= 60; index++)
{
    frames.Add(42, "main", index / 60.0);
    frames.Add(99, "other-process", index / 240.0);
}

Check(Math.Abs(frames.Read()!.Value - 60) < 0.01, "Sessenta apresentações por segundo correspondem a 60 FPS");

for (int index = 0; index <= 30; index++)
{
    frames.Add(42, "secondary", index / 30.0);
}

Check(Math.Abs(frames.Read()!.Value - 60) < 0.01, "Não soma cadeias ou processos diferentes");
frames.Add(42, "main", double.NaN);
frames.Add(42, "main", 0.1);
Check(Math.Abs(frames.Read()!.Value - 60) < 0.01, "Ignora eventos inválidos e fora de ordem");
frames.SelectProcess(100);
Check(frames.Read() is null, "Trocar o processo limpa o FPS anterior");
frames.Add(42, "main", 2.0);
Check(frames.Read() is null, "Ignora quadros do processo anterior");

for (int index = 0; index <= 144; index++)
{
    frames.Add(100, "main", 10 + index / 144.0);
}

Check(Math.Abs(frames.Read()!.Value - 144) < 0.01, "Janela móvel acompanha 144 FPS");
await Task.Delay(2100);
Check(frames.Read() is null, "FPS expira sem quadros recentes");
TelemetrySnapshot empty = new();
TelemetrySnapshot roundTrip = JsonSerializer.Deserialize<TelemetrySnapshot>(JsonSerializer.Serialize(empty))!;
Check(roundTrip.CpuTemperature is null && roundTrip.Fps is null, "Protocolo preserva sensores indisponíveis");

if (args.Contains("--pipe"))
{
    int pipeIndex = Array.IndexOf(args, "--pipe-name");
    string pipeName = pipeIndex >= 0 ? args[pipeIndex + 1] : Protocol.PipeName;
    async Task<TelemetrySnapshot> ReadSnapshot(bool fpsEnabled, int sensorIntervalMs = 2000, long hardwareRefreshToken = 0)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(15));
        using NamedPipeClientStream pipe = new(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(timeout.Token);
        byte[] request = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(
            new TelemetryRequest(Protocol.Version, Environment.ProcessId, fpsEnabled, null, sensorIntervalMs, hardwareRefreshToken)) + "\n");
        await pipe.WriteAsync(request, timeout.Token);
        using StreamReader reader = new(pipe);
        string? json = await reader.ReadLineAsync(timeout.Token);
        return JsonSerializer.Deserialize<TelemetrySnapshot>(json!)!;
    }

    TelemetrySnapshot snapshot = await ReadSnapshot(false);
    Check(snapshot.Version == Protocol.Version, "Conexão real com o coletor pelo pipe versionado");
    Check(snapshot.RamTotalGb > 0 && snapshot.RamUsedGb >= 0 && snapshot.RamUsedGb <= snapshot.RamTotalGb,
        "Coletor retorna memória física válida");
    Check(snapshot.Fps is null && snapshot.FpsStatus == "FPS desativado", "Coleta de FPS respeita desativação");
    Console.WriteLine(JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));

    using (NamedPipeClientStream invalid = new(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous))
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
        await invalid.ConnectAsync(timeout.Token);
        await invalid.WriteAsync(Encoding.UTF8.GetBytes("not-json\n"), timeout.Token);
    }

    snapshot = await ReadSnapshot(false);
    Check(snapshot.RamTotalGb > 0, "Coletor sobrevive a uma solicitação malformada");
    Check(snapshot.CollectorRevision >= 2 && snapshot.GpuReadings.Length == snapshot.Gpus.Length,
        "Coletor retorna todas as GPUs com leituras independentes");

    foreach (int requestedInterval in new[] { 500, 5000 })
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            snapshot = await ReadSnapshot(false, requestedInterval);
            if (snapshot.SensorIntervalMs == requestedInterval) break;
            await Task.Delay(100);
        }
        Check(snapshot.SensorIntervalMs == requestedInterval, $"Coletor real aplicou intervalo de {requestedInterval} ms");
    }
    long refreshToken = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    for (int attempt = 0; attempt < 50; attempt++)
    {
        snapshot = await ReadSnapshot(false, 500, refreshToken);
        if (snapshot.HardwareRefreshToken == refreshToken) break;
        await Task.Delay(100);
    }
    Check(snapshot.CollectorRevision >= 3 && snapshot.HardwareRefreshToken == refreshToken,
        "Coletor real refez a detecção dos componentes e confirmou a releitura");
    Check(snapshot.RamConfiguredSpeedsMtps.All(speed => speed > 0) &&
        snapshot.GpuReadings.All(gpu => gpu.MemoryClockMhz is null || gpu.MemoryClockMhz >= 0),
        "Velocidades de memória são válidas ou explicitamente indisponíveis");
    Console.WriteLine($"RAM configurada: {string.Join('/', snapshot.RamConfiguredSpeedsMtps)} MT/s; " +
        $"VRAM: {string.Join('/', snapshot.GpuReadings.Select(gpu => gpu.MemoryClockMhz?.ToString() ?? "—"))} MHz.");
    Check((snapshot.CpuUsagePercent is null or >= 0 and <= 100) &&
        snapshot.GpuReadings.All(gpu => gpu.UsagePercent is null or >= 0 and <= 100),
        "Uso de CPU/GPU precisa estar entre zero e cem ou indisponível");
}

Console.WriteLine($"{assertions} verificações passaram.");
await BrowserChecks.RunAsync();
await ConfigurationChecks.RunAsync();
PulseFeatureChecks.Run();
ResourceChecks.Run();
if (args.Contains("--browser-only"))
{
    return;
}
OverlayChecks.Run(args.Contains("--preview") ? Path.GetFullPath("artifacts/overlay-preview.png") : null);
HoverChecks.Run();
AnimationChecks.Run();
SettingsChecks.Run();
