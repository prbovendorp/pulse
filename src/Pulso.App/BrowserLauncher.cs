using System.Diagnostics;
using Microsoft.Win32;

namespace Pulso.App;

internal sealed record BrowserInstallation(string Name, string Executable, string ExtensionsPage);

internal static class BrowserLauncher
{
    public static BrowserInstallation[] FindInstalled()
    {
        List<BrowserInstallation> installed = new();
        foreach (var browser in new[]
        {
            (Name: "Google Chrome", File: "chrome.exe", Relative: @"Google\Chrome\Application\chrome.exe", Page: "chrome://extensions/"),
            (Name: "Microsoft Edge", File: "msedge.exe", Relative: @"Microsoft\Edge\Application\msedge.exe", Page: "edge://extensions/")
        })
        {
            List<string> candidates = new();
            foreach (string hive in new[] { "HKEY_CURRENT_USER", "HKEY_LOCAL_MACHINE" })
            {
                if (Registry.GetValue(hive + @"\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + browser.File, "", null) is string registered)
                {
                    candidates.Add(registered.Trim('"'));
                }
            }

            foreach (Environment.SpecialFolder root in new[]
            {
                Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolder.ProgramFilesX86,
                Environment.SpecialFolder.LocalApplicationData
            })
            {
                candidates.Add(Path.Combine(Environment.GetFolderPath(root), browser.Relative));
            }

            string? executable = candidates.FirstOrDefault(File.Exists);
            if (executable is not null)
            {
                installed.Add(new BrowserInstallation(browser.Name, executable, browser.Page));
            }
        }

        return installed.ToArray();
    }

    public static void OpenExtensions(BrowserInstallation browser)
    {
        ProcessStartInfo start = new(browser.Executable) { UseShellExecute = true };
        start.ArgumentList.Add(browser.ExtensionsPage);
        using Process? process = Process.Start(start);
    }
}
