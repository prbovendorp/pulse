using Pulso.App;
using Pulso.Contracts;
using Pulso.Service;

internal static class ConfigurationChecks
{
    public static async Task RunAsync()
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        TelemetrySnapshot sample = new()
        {
            CpuName = "Intel Core i7-12700H",
            GpuId = "gpu1",
            RamConfiguredSpeedsMtps = [3200],
            GpuReadings =
            [
                new("gpu1", "NVIDIA GeForce RTX 3060", 52, 1800, 2, 6, 7000),
                new("gpu2", "Intel Iris Xe", 45, 1200, 0.5, 2, null)
            ],
            Gpus = [new("gpu1", "NVIDIA GeForce RTX 3060"), new("gpu2", "Intel Iris Xe")]
        };
        AppSettings settings = new() { GpuIds = ["gpu1", "gpu2"] };
        OverlayRow[] rows = OverlayLayout.BuildRows(settings, sample);
        Check(rows.Length == 7 && rows[2].Label == "GPU 1" && rows[4].Label == "GPU 2",
            "Duas GPUs devem produzir linhas separadas de GPU e VRAM.");
        Check(rows[3].Value.Contains("2,0") || rows[3].Value.Contains("2.0"), "VRAM da primeira GPU foi misturada.");
        Check(rows[1].Value.Contains("3200 MT/s") && rows[3].Value.Contains("7000 MHz"),
            "RAM e VRAM precisam exibir suas velocidades com unidades corretas.");
        Check(rows[5].Value.Contains("— MHz"), "VRAM sem clock não pode inventar uma frequência.");
        settings.ShowComponentNames = true;
        rows = OverlayLayout.BuildRows(settings, sample);
        Check(rows[0].Label == sample.CpuName && rows[2].Label.Contains("RTX 3060") && rows[4].Label.Contains("Iris Xe"),
            "Nomes de componentes devem corresponder aos dispositivos selecionados.");
        settings.GpuIds = ["gpu2"];
        Check(OverlayLayout.BuildRows(settings, sample)[2].Label == "Intel Iris Xe", "Seleção de uma GPU não foi preservada.");
        settings.GpuIds = ["missing"];
        Check(OverlayLayout.BuildRows(settings, sample)[2].Value.Contains('—'), "GPU ausente não pode usar valores de outra.");
        Check(AppSettings.CleanTitle("  Meu PC\r\n\t  ") == "Meu PC", "Título precisa ser uma linha limpa.");
        Check(AppSettings.CleanTitle(new string('x', 100)).Length == 80, "Título excedeu o limite.");
        settings.GpuIds = ["gpu1", "gpu2"];
        settings.OverlayTitle = "Meu computador";
        using Bitmap original = OverlayRenderer.Render(settings, sample, 96);
        settings.OverlayScalePercent = 150;
        using Bitmap larger = OverlayRenderer.Render(settings, sample, 96);
        Check(larger.Width > original.Width * 1.4 && larger.Height > original.Height * 1.4, "Escala precisa aumentar o painel inteiro.");
        settings.OverlayScalePercent = 100;
        settings.OverlayTitle = "";
        using Bitmap noTitle = OverlayRenderer.Render(settings, sample, 96);
        Check(noTitle.Height < original.Height, "Título vazio não deve ocupar uma linha.");
        Directory.CreateDirectory("artifacts");
        settings.OverlayTitle = "Meu computador";
        settings.CpuDisplayName = "Meu i7";
        settings.RamDisplayName = "DDR4 principal";
        settings.GpuDisplayNames["gpu1"] = "Minha RTX";
        settings.VramDisplayNames["gpu1"] = "Memória de vídeo";
        string settingsPath = Path.GetFullPath("artifacts/component-name-settings-test.json");
        settings.Save(settingsPath);
        AppSettings loaded = AppSettings.Load(settingsPath);
        OverlayRow[] renamed = OverlayLayout.BuildRows(loaded, sample);
        Check(renamed[0].Label == "Meu i7" && renamed[1].Label == "DDR4 principal" &&
            renamed[2].Label == "Minha RTX" && renamed[3].Label == "Memória de vídeo",
            "Os nomes personalizados precisam sobreviver à gravação e à leitura das configurações.");
        loaded.RestoreComponentNames();
        Check(OverlayLayout.BuildRows(loaded, sample)[0].Label == sample.CpuName,
            "Restaurar precisa voltar ao nome detectado pelo sistema.");
        Check(Path.GetFileName(InstallationPaths.Root) == "Prbov" &&
            InstallationPaths.CollectorExecutable.StartsWith(InstallationPaths.Root + Path.DirectorySeparatorChar),
            "O destino instalado deve permanecer na pasta Prbov de Arquivos de Programas.");
        using Bitmap preview = OverlayRenderer.Render(settings, sample, 96);
        preview.Save(Path.GetFullPath("artifacts/configuration-preview.png"), System.Drawing.Imaging.ImageFormat.Png);

        int count = 0;
        int refreshed = 0;
        using SensorSampler sampler = new(_ =>
        {
            Interlocked.Increment(ref count);
            Thread.Sleep(40);
            return new TelemetrySnapshot { CollectorRevision = 3 };
        }, CancellationToken.None, () => Interlocked.Increment(ref refreshed));
        sampler.Configure(null, 500);
        await Task.Delay(1800);
        Check(count >= 3 && count <= 6, "Amostragem de 0,5 s não respeitou o intervalo real.");
        sampler.Configure(null, 5000);
        await Task.Delay(200);
        int slowerCount = Volatile.Read(ref count);
        await Task.Delay(650);
        Check(count == slowerCount && sampler.Current.SensorIntervalMs == 5000, "Amostragem de 5 s não reduziu as leituras.");
        sampler.Configure(null, 500);
        await Task.Delay(200);
        Check(count > slowerCount && sampler.Current.SensorIntervalMs == 500, "Mudança de intervalo não acordou o amostrador.");
        sampler.Configure(null, 500, 123);
        await Task.Delay(200);
        Check(refreshed == 1 && sampler.Current.HardwareRefreshToken == 123, "Reler deve refazer a detecção e confirmar o pedido.");
        sampler.Configure(null, 500, 123);
        await Task.Delay(200);
        Check(refreshed == 1, "Repetir a solicitação não pode redetectar hardware a cada atualização.");
        Console.WriteLine("OK: Múltiplas GPUs, nomes, título, escala e intervalos reais de 0,5 s a 5 s.");
    }
}
