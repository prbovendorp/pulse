using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pulso.Contracts;

namespace Pulso.Service;

// Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
internal sealed class CollectorWorker(ILogger<CollectorWorker> logger, CollectorEndpoint endpoint) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using SensorCollector sensors = new();
        using SensorSampler sampler = new(sensors.Read, stoppingToken, sensors.RefreshHardware);
        using PresentMonCollector presentMon = new();
        DateTimeOffset lastRequest = DateTimeOffset.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using NamedPipeServerStream pipe = CreatePipe();
                using CancellationTokenSource idleTimeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                idleTimeout.CancelAfter(TimeSpan.FromSeconds(3));

                try
                {
                    await pipe.WaitForConnectionAsync(idleTimeout.Token);
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    if (DateTimeOffset.UtcNow - lastRequest > TimeSpan.FromSeconds(15))
                    {
                        presentMon.Stop();
                    }

                    continue;
                }

                // Bound both the request size and its duration; clients cannot send commands.
                using CancellationTokenSource requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                requestTimeout.CancelAfter(TimeSpan.FromSeconds(2));
                string requestJson = await ReadRequestAsync(pipe, requestTimeout.Token);
                TelemetryRequest? request = JsonSerializer.Deserialize<TelemetryRequest>(requestJson);

                if (request is null || request.Version != Protocol.Version || request.ForegroundProcessId < 0)
                {
                    continue;
                }

                lastRequest = DateTimeOffset.UtcNow;

                sampler.Configure(request.GpuId, request.SensorIntervalMs, request.HardwareRefreshToken);

                (double? fps, string fpsStatus) = presentMon.Read(request.ForegroundProcessId, request.FpsEnabled,
                    request.FrameTimeEnabled && request.FpsEnabled);
                (FrameTimePoint[] frameTimes, string frameSource) = presentMon.ReadFrameTimes();
                TelemetrySnapshot response = sampler.Current with
                {
                    ForegroundProcessId = request.ForegroundProcessId,
                    Fps = fps,
                    FrameTimes = frameTimes,
                    FrameTimeSource = frameSource,
                    FpsStatus = fpsStatus
                };

                byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(response) + "\n");
                await pipe.WriteAsync(bytes, requestTimeout.Token);
                await pipe.FlushAsync(requestTimeout.Token);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception) when (exception is IOException or JsonException or OperationCanceledException)
            {
                logger.LogDebug(exception, "Cliente desconectado ou solicitação inválida.");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falha na coleta. Nova tentativa em dois segundos.");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private NamedPipeServerStream CreatePipe()
    {
        PipeSecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
            PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            WindowsIdentity.GetCurrent().User!,
            PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.InteractiveSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            endpoint.PipeName, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous,
            4096, 16384, security);
    }

    private static async Task<string> ReadRequestAsync(Stream stream, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[2048];
        int count = 0;

        while (count < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(count, 1), cancellationToken);

            if (read == 0)
            {
                throw new IOException("Solicitação incompleta.");
            }

            if (buffer[count++] == (byte)'\n')
            {
                return Encoding.UTF8.GetString(buffer, 0, count - 1);
            }
        }

        throw new IOException("Solicitação excede o limite.");
    }
}
