using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;

namespace Pulso.App;

internal static class BrowserIntegrationSetup
{
    public static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pulso", "Browser");

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public static string Configure()
    {
        Directory.CreateDirectory(DirectoryPath);
        string extensionDirectory = Path.Combine(DirectoryPath, "Extension");
        Directory.CreateDirectory(extensionDirectory);

        foreach (string file in new[] { "manifest.json", "video.js", "background.js", "LEIA-ME.txt" })
        {
            using Stream resource = typeof(BrowserIntegrationSetup).Assembly
                .GetManifestResourceStream("Pulso.Extension." + file)!;
            using FileStream output = File.Create(Path.Combine(extensionDirectory, file));
            resource.CopyTo(output);
        }

        // Chrome provides the extension origin as the first argument to this executable.
        // Point at the existing executable: no second runtime or privileged service is required.
        string manifestPath = Path.Combine(DirectoryPath, "com.pulso.browser.json");
        var manifest = new
        {
            name = "com.pulso.browser",
            description = "Ponte local de FPS de vídeo para o Pulse",
            path = Environment.ProcessPath,
            type = "stdio",
            allowed_origins = new[] { BrowserNativeHost.Origin }
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));

        foreach (string browser in new[] { @"Google\Chrome", @"Microsoft\Edge" })
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(
                @"Software\" + browser + @"\NativeMessagingHosts\com.pulso.browser");
            key.SetValue("", manifestPath);
        }

        return extensionDirectory;
    }

    public static void ShowInstructions()
    {
        try
        {
            string extensionDirectory = Configure();
            using BrowserSetupForm assistant = new(extensionDirectory);
            assistant.ShowDialog();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(exception.Message, "Pulse — integração do navegador");
        }
    }
}
