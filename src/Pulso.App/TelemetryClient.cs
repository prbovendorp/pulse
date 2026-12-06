using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Pulso.Contracts;

namespace Pulso.App;

internal static class TelemetryClient
{
    public static async Task<TelemetrySnapshot> ReadAsync(TelemetryRequest request, CancellationToken cancellationToken)
    {
        using NamedPipeClientStream pipe = new(".", Protocol.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(cancellationToken);
        byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request) + "\n");
        await pipe.WriteAsync(bytes, cancellationToken);
        await pipe.FlushAsync(cancellationToken);

        using StreamReader reader = new(pipe, Encoding.UTF8);
        string? response = await reader.ReadLineAsync(cancellationToken);
        TelemetrySnapshot snapshot = JsonSerializer.Deserialize<TelemetrySnapshot>(response ?? "")
            ?? throw new IOException("Resposta vazia do coletor.");

        if (snapshot.Version != Protocol.Version)
        {
            throw new IOException("Versão do coletor incompatível; atualize o serviço.");
        }

        return snapshot;
    }
}
