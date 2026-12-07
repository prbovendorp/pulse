using Pulso.App;
using Pulso.Contracts;
using Pulso.Service;

internal static class PulseFeatureChecks
{
    private sealed class NativeWindowFixture : NativeWindow, IDisposable
    {
        public NativeWindowFixture()
        {
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
        }

        public void Dispose()
        {
            DestroyHandle();
        }
    }

    public static void Run()
    {
        static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        using (GlobalHotkey shortcut = new(() => { }))
        {
            if (shortcut.Registered)
            {
                using GlobalHotkey duplicate = new(() => { });
                Check(!duplicate.Registered, "Atalho global deve detectar combinação já registrada.");
                using NativeWindowFixture conflict = new();
                Check(!NativeMethods.RegisterHotKey(conflict.Handle, 42, 0x2 | 0x1, (uint)Keys.F10),
                    "Atalho deve registrar Ctrl+Alt+F10, sem substituir Alt por Shift.");
            }
        }
        Dictionary<string, FrequencyPeak> frequencies = new();
        DateTimeOffset measuredAt = DateTimeOffset.UtcNow;
        Check(FrequencyHistory.Record(frequencies, "cpu", "CPU", 4500, measuredAt), "Salvar primeira frequência.");
        Check(!FrequencyHistory.Record(frequencies, "cpu", "CPU", 4500, measuredAt.AddMinutes(1)), "Empate preserva horário.");
        Check(!FrequencyHistory.Record(frequencies, "cpu", "CPU", double.NaN, measuredAt), "Ignorar frequência inválida.");
        Check(FrequencyHistory.Record(frequencies, "cpu", "CPU", 4600, measuredAt.AddMinutes(2)), "Salvar frequência maior.");
        DateTimeOffset first = new(2026, 12, 3, 14, 0, 0, TimeSpan.Zero);
        Check(GpuLoadSelection.Read([("GPU Core", 32), ("D3D 3D", 80)]) == 32,
            "Sensor de núcleo disponível deve ter prioridade no uso da GPU.");
        Check(GpuLoadSelection.Read([("D3D 3D", 25), ("D3D Video Decode", 60), ("GPU Memory", 99)]) == 60,
            "GPU sem sensor de núcleo deve usar o motor D3D mais ocupado, sem somar motores ou VRAM.");
        Check(GpuLoadSelection.Read([("GPU Core", double.NaN), ("GPU Memory", 99)]) is null,
            "Sensores inválidos ou carga de memória não podem virar uso de GPU.");
        TelemetrySnapshot snapshot = new()
        {
            Timestamp = first,
            CpuName = "CPU teste",
            CpuTemperature = 72,
            CpuUsagePercent = 24,
            GpuReadings = [new("gpu", "GPU teste", 57, 1700, 1, 6, 7000, 68)]
        };
        AppSettings settings = new();
        Check(TemperatureRecords.Update(settings, snapshot), "Primeiras temperaturas devem iniciar os registros.");
        Check(!TemperatureRecords.Update(settings, snapshot with { Timestamp = first.AddMinutes(1) }),
            "Temperatura igual não pode substituir o horário do recorde.");
        Check(!TemperatureRecords.Update(settings, snapshot with
        {
            CpuTemperature = double.NaN,
            GpuReadings = [new("gpu", "GPU teste", null, null, null, null)]
        }),
            "Sensor ausente ou inválido não pode substituir recordes.");
        Check(TemperatureRecords.Update(settings, snapshot with { CpuTemperature = 84, Timestamp = first.AddMinutes(2) }),
            "Uma máxima maior deve substituir temperatura e horário.");
        Check(settings.TemperaturePeaks["cpu:CPU teste"].RecordedAt == first.AddMinutes(2) &&
            settings.TemperaturePeaks["gpu:gpu:GPU teste"].RecordedAt == first,
            "Os horários de CPU e GPU precisam ser independentes.");
        string path = Path.GetFullPath("artifacts/pulse-peak-settings-test.json");
        settings.CpuDisplayName = "Apelido preservado";
        settings.OverlayMonitor = "monitor de teste";
        settings.StartMinimized = true;
        settings.Save(path);
        AppSettings restored = AppSettings.Load(path);
        Check(restored.TemperaturePeaks["cpu:CPU teste"].Celsius == 84 && restored.CpuDisplayName == "Apelido preservado",
            "Máximas e preferências anteriores devem sobreviver à reabertura.");
        Check(restored.FrequencyPeaks["gpu:gpu:GPU teste"].Mhz == 1700 && restored.StartMinimized && restored.OverlayMonitor == "monitor de teste",
            "Frequências, monitor e início minimizado persistem ao reabrir.");
        int samplingCount = 0;
        using (SensorSampler sampler = new(_ =>
        {
            int sequence = Interlocked.Increment(ref samplingCount);
            return new TelemetrySnapshot
            {
                CpuName = "CPU capturada",
                CpuTemperature = sequence == 2 ? 95 : 70,
                CpuClockMhz = sequence == 2 ? 5000 : 3500,
                Timestamp = first.AddSeconds(sequence)
            };
        }, CancellationToken.None))
        {
            sampler.Configure(null, 500);
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(4);
            while ((samplingCount < 3 || sampler.Current.CpuTemperature != 70) && DateTimeOffset.UtcNow < deadline)
            {
                Thread.Sleep(25);
            }
            Check(sampler.Current.FrequencyPeaks["cpu:CPU capturada"].Mhz == 5000,
                "Coletor retém o pico de frequência entre consultas.");
            AppSettings delayedClient = new();
            TemperatureRecords.Update(delayedClient, sampler.Current);
            Check(delayedClient.TemperaturePeaks["cpu:CPU capturada"] is { Celsius: 95 } measured &&
                measured.RecordedAt == first.AddSeconds(2),
                "Coletor deve reter pico e horário mesmo quando o cliente só consulta depois da queda.");
        }
        string oldSettings = Path.GetFullPath("artifacts/pulse-old-settings-test.json");
        File.WriteAllText(oldSettings, """
            { "CpuDisplayName": "CPU antiga", "GpuDisplayNames": { "gpu": "Minha GPU" },
              "UpdateIntervalMs": 5000, "FontFamily": "Bahnschrift", "OverlayTitle": "Meu PC",
              "GpuIds": ["gpu"], "BackgroundOpacity": 60 }
            """);
        AppSettings migrated = AppSettings.Load(oldSettings);
        Check(migrated.CpuDisplayName == "CPU antiga" && migrated.GpuDisplayNames["gpu"] == "Minha GPU" &&
            migrated.UpdateIntervalMs == 5000 && migrated.BackgroundOpacity == 60 &&
            migrated.ShowFrameTime && migrated.TemperaturePeaks.Count == 0,
            "Configurações anteriores precisam carregar os novos padrões sem perder preferências.");
        OverlayRow[] rows = OverlayLayout.BuildRows(settings, snapshot);
        Check(rows[0].Value.StartsWith("24 %") && rows[2].Value.StartsWith("68 %"),
            "Uso de CPU e GPU deve ser o primeiro valor da respectiva linha.");
        Check(!rows.Any(row => row.Value.Contains("84") || row.Value.Contains("14:02")),
            "Máximas e horários não podem aparecer nas linhas do overlay.");

        FrameWindow frames = new() { GraphEnabled = true };
        frames.SelectProcess(42);
        double time = 0;
        frames.Add(42, "main", time);
        for (int index = 0; index < 700; index++)
        {
            time += index == 250 ? 0.120 : 1 / 120.0;
            frames.Add(42, "main", time);
        }
        _ = frames.Read();
        (FrameTimePoint[] points, string source) = frames.ReadFrameTimes();
        Check(points.Length is > 2 and <= 200 && points.Max(point => point.Milliseconds) > 119,
            "Redução do frametime deve preservar picos curtos e limitar o pacote.");
        Check(points[0].AgeSeconds > 5 && source.Contains("main"), "O gráfico precisa reter dez segundos da mesma fonte.");
        frames.SelectProcess(100);
        Check(frames.ReadFrameTimes().Points.Length == 0, "Trocar de processo precisa limpar o gráfico anterior.");
        BrowserVideoSample video = new()
        {
            HasVideo = true,
            VideoFps = 30,
            FrameTimes = [new(0, 33.3)],
            VideoSource = "aba1"
        };
        TelemetrySnapshot browser = BrowserTelemetry.Apply(snapshot with { FrameTimes = points }, video, true, true);
        Check(browser.FrameTimes.Length == 1 && browser.FrameTimes[0].Milliseconds == 33.3,
            "Frametime do vídeo deve substituir o do navegador.");
        Check(BrowserTelemetry.Apply(snapshot with { FrameTimes = points }, video with { Paused = true }, true, true)
            .FrameTimes.Length == 0, "Vídeo pausado não pode manter curva antiga.");

        using Bitmap chart = OverlayRenderer.Render(settings, OverlayPreview.IllustrativeData(), 96);
        bool magenta = false;
        for (int y = chart.Height / 2; y < chart.Height; y++)
        {
            for (int x = 0; x < chart.Width; x++)
            {
                Color pixel = chart.GetPixel(x, y);
                magenta |= pixel.R > 200 && pixel.B > 170 && pixel.G < 130;
            }
        }
        Check(magenta, "A curva de frametime precisa ser desenhada em magenta.");
        chart.Save(Path.GetFullPath("artifacts/pulse-overlay-preview.png"));
        Console.WriteLine("OK: Uso de CPU/GPU, máximas persistentes, horários, frametime, picos e isolamento de fontes.");
    }
}
