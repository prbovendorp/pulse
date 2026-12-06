using System.IO.Pipes;
using System.Text.Json;
using Pulso.Contracts;

namespace Pulso.App;

internal static class BrowserNativeHost
{
    public const string ExtensionId = "ecmpjmgjjokomfeobhnhdolkckmmkbfb";
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public const string Origin = "chrome-extension://" + ExtensionId + "/";

    public static async Task RunAsync()
    {
        Dictionary<int, ProcessTree.Entry> processes = ProcessTree.Read();
        int parent = processes.GetValueOrDefault(Environment.ProcessId)?.ParentId ?? 0;
        // Chromium on Windows may launch a native host through an intermediate command process.
        int root = ProcessTree.FindBrowserAncestor(parent, processes);

        if (root == 0)
        {
            return;
        }

        using Stream input = Console.OpenStandardInput();

        try
        {
            while (await MessageFraming.ReadAsync<BrowserVideoSample>(input, CancellationToken.None) is { } sample)
            {
                using CancellationTokenSource timeout = new(TimeSpan.FromMilliseconds(250));

                try
                {
                    using NamedPipeClientStream pipe = new(".", BrowserTelemetry.PipeName, PipeDirection.Out,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.ConnectAsync(timeout.Token);
                    await MessageFraming.WriteAsync(pipe, sample with
                    {
                        BrowserProcessId = root,
                        NativeHostProcessId = Environment.ProcessId
                    }, timeout.Token);
                }
                catch (Exception exception) when (exception is IOException or OperationCanceledException or UnauthorizedAccessException)
                {
                    // The overlay can be closed while the extension remains installed.
                }
            }
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            // EOF, invalid framing or browser shutdown ends this host without opening a window.
        }
    }
}
