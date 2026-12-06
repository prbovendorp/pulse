using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pulso.Contracts;
using Pulso.Service;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = Protocol.ServiceName);
string pipeName = Protocol.PipeName;
int diagnosticIndex = Array.IndexOf(args, "--diagnostic-pipe");
if (diagnosticIndex >= 0)
{
    if (diagnosticIndex + 1 >= args.Length ||
        !System.Text.RegularExpressions.Regex.IsMatch(args[diagnosticIndex + 1], @"^Pulso\.Test\.[a-f0-9]{16}$"))
    {
        throw new ArgumentException("Nome inválido para pipe de diagnóstico.");
    }
    pipeName = args[diagnosticIndex + 1];
}
builder.Services.AddSingleton(new CollectorEndpoint(pipeName));
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
builder.Services.AddHostedService<CollectorWorker>();
await builder.Build().RunAsync();
