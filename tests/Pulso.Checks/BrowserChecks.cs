using System.Buffers.Binary;
using Pulso.App;
using Pulso.Contracts;

internal static class BrowserChecks
{
    public static async Task RunAsync()
    {
        static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        BrowserVideoSample video = new()
        {
            BrowserProcessId = 100,
            NativeHostProcessId = 200,
            Focused = true,
            HasVideo = true,
            VideoFps = 30
        };
        BrowserTelemetry telemetry = new();
        telemetry.Accept(video, now);
        Check(telemetry.Get(100, now)?.VideoFps == 30, "Leitura de vídeo não foi recebida.");
        Check(telemetry.Get(101, now) is null, "Misturou outro navegador/processo.");
        Check(telemetry.Get(100, now.AddSeconds(3)) is null, "Não expirou a leitura antiga.");
        telemetry.Accept(video with { NativeHostProcessId = 201, Focused = false }, now);
        Check(telemetry.Get(100, now)?.VideoFps == 30, "Um perfil em segundo plano apagou a leitura do perfil ativo.");

        TelemetrySnapshot browser = new() { Fps = 144 };
        Check(BrowserTelemetry.Apply(browser, video, true, true).Fps == 30, "Vídeo deve ter prioridade sobre o FPS do navegador.");
        Check(BrowserTelemetry.Apply(browser, video with { Paused = true }, true, true).Fps == 0, "Vídeo pausado deve mostrar zero.");
        Check(BrowserTelemetry.Apply(browser, video with { HasVideo = false }, true, true).Fps == 144,
            "Sem vídeo deve preservar o FPS do navegador.");
        Check(BrowserTelemetry.Apply(browser, video with { VideoFps = null }, true, true).Fps is null,
            "Vídeo sem amostra não pode usar o FPS do navegador.");
        Check(BrowserTelemetry.Apply(browser, video, false, true).Fps == 144, "Outro aplicativo não pode usar o FPS do vídeo.");
        Check(BrowserTelemetry.Apply(new TelemetrySnapshot(), video, true, false).Fps is null, "FPS desativado não pode usar a extensão.");

        using MemoryStream framed = new();
        await MessageFraming.WriteAsync(framed, video, CancellationToken.None);
        framed.Position = 0;
        BrowserVideoSample? decoded = await MessageFraming.ReadAsync<BrowserVideoSample>(framed, CancellationToken.None);
        Check(decoded?.VideoFps == video.VideoFps && decoded.BrowserProcessId == video.BrowserProcessId &&
            decoded.FrameTimes.SequenceEqual(video.FrameTimes), "Protocolo binário do Native Messaging não preservou a mensagem.");
        Check(await MessageFraming.ReadAsync<BrowserVideoSample>(framed, CancellationToken.None) is null,
            "EOF deve encerrar a leitura.");
        using MemoryStream oversized = new();
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, 1000000);
        oversized.Write(header);
        oversized.Position = 0;
        bool rejected = false;

        try
        {
            await MessageFraming.ReadAsync<BrowserVideoSample>(oversized, CancellationToken.None);
        }
        catch (IOException)
        {
            rejected = true;
        }

        Check(rejected, "Mensagens excessivas devem ser rejeitadas.");
        Dictionary<int, ProcessTree.Entry> tree = new()
        {
            [1] = new(1, 0, "explorer.exe"),
            [10] = new(10, 1, "chrome.exe"),
            [11] = new(11, 10, "chrome.exe"),
            [12] = new(12, 11, "Pulso.exe"),
            [13] = new(13, 11, "cmd.exe"),
            [20] = new(20, 1, "msedge.exe")
        };
        Check(ProcessTree.BrowserRoot(11, tree) == 10, "Não encontrou a raiz do processo de GPU.");
        Check(ProcessTree.BrowserRoot(20, tree) == 20, "Misturou Chrome e Edge.");
        Check(ProcessTree.BrowserRoot(12, tree) == 0, "Identificou um aplicativo comum como navegador.");
        Check(ProcessTree.FindBrowserAncestor(13, tree) == 10, "Não reconheceu o lançador intermediário de Native Messaging do Windows.");
        Check(ProcessTree.Read().ContainsKey(Environment.ProcessId), "Snapshot nativo de processos não funcionou.");
        Dictionary<int, ProcessTree.Entry> liveProcesses = ProcessTree.Read();
        ProcessTree.Entry? liveBrowser = liveProcesses.Values.FirstOrDefault(entry =>
            ProcessTree.IsBrowser(entry.Name) && ProcessTree.BrowserRoot(entry.Id, liveProcesses) == entry.Id);

        if (liveBrowser is not null)
        {
            BrowserTarget resolved = await new BrowserProcessResolver().ResolveAsync(liveBrowser.Id);
            Check(resolved.RootProcessId == liveBrowser.Id, "O navegador real não foi reconhecido.");
            Check(liveProcesses.ContainsKey(resolved.PresentationProcessId), "Processo de apresentação resolvido não existe.");
            Console.WriteLine($"OK: Resolução do navegador real: janela {liveBrowser.Id}, apresentação {resolved.PresentationProcessId}.");
        }

        Console.WriteLine("OK: Prioridade de vídeo, pausa, ausência de vídeo, expiração, perfis, protocolo e árvore de processos.");
    }
}
