using System.Diagnostics;
using System.Management;

namespace Pulso.App;

internal sealed record BrowserTarget(int WindowProcessId, int RootProcessId, int PresentationProcessId)
{
    public bool IsBrowser => RootProcessId > 0;
}

// Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
internal sealed class BrowserProcessResolver
{
    private BrowserTarget? cached;
    private DateTimeOffset cacheExpires;

    public async Task<BrowserTarget> ResolveAsync(int windowProcessId)
    {
        if (cached?.WindowProcessId == windowProcessId && DateTimeOffset.UtcNow < cacheExpires)
        {
            return cached;
        }

        cached = await Task.Run(() => Resolve(windowProcessId));
        cacheExpires = DateTimeOffset.UtcNow.AddSeconds(5);
        return cached;
    }

    private static BrowserTarget Resolve(int windowProcessId)
    {
        int root = 0;
        try
        {
            using Process foreground = Process.GetProcessById(windowProcessId);

            if (!ProcessTree.IsBrowser(foreground.ProcessName + ".exe"))
            {
                return new BrowserTarget(windowProcessId, 0, windowProcessId);
            }

            root = ProcessTree.BrowserRoot(windowProcessId, ProcessTree.Read());

            if (root == 0)
            {
                return new BrowserTarget(windowProcessId, 0, windowProcessId);
            }

            System.Management.EnumerationOptions options = new() { Timeout = TimeSpan.FromSeconds(2) };
            using ManagementObjectSearcher searcher = new(new ManagementScope("root\\CIMV2"),
                new ObjectQuery($"SELECT ProcessId, CommandLine FROM Win32_Process WHERE ParentProcessId = {root}"), options);
            using ManagementObjectCollection processes = searcher.Get();

            foreach (ManagementObject process in processes)
            {
                using (process)
                {
                    string commandLine = process["CommandLine"] as string ?? "";

                    if (commandLine.Contains("--type=gpu-process", StringComparison.Ordinal))
                    {
                        return new BrowserTarget(windowProcessId, root, Convert.ToInt32(process["ProcessId"]));
                    }
                }
            }

            return new BrowserTarget(windowProcessId, root, root);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or
            System.ComponentModel.Win32Exception or ManagementException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            return new BrowserTarget(windowProcessId, root, root > 0 ? root : windowProcessId);
        }
    }
}
