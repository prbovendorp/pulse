using System.Buffers.Binary;
using System.Text.Json;

namespace Pulso.App;

internal static class MessageFraming
{
    public static async Task<T?> ReadAsync<T>(Stream stream, CancellationToken cancellationToken)
    {
        byte[] header = new byte[4];
        int firstByte = await stream.ReadAsync(header.AsMemory(0, 1), cancellationToken);

        if (firstByte == 0)
        {
            return default;
        }

        await stream.ReadExactlyAsync(header.AsMemory(1), cancellationToken);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);

        if (length <= 0 || length > 32768)
        {
            throw new IOException("Tamanho inválido da mensagem do navegador.");
        }

        byte[] message = new byte[length];
        await stream.ReadExactlyAsync(message, cancellationToken);
        return JsonSerializer.Deserialize<T>(message);
    }

    public static async Task WriteAsync<T>(Stream stream, T message, CancellationToken cancellationToken)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, body.Length);
        await stream.WriteAsync(header, cancellationToken);
        await stream.WriteAsync(body, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
