namespace Pulso.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        string? installerAction = args.FirstOrDefault(argument => argument is
            "--installer-stop-service" or "--installer-install-service" or "--installer-uninstall-service");
        if (installerAction is not null)
        {
            Environment.ExitCode = ServiceSetup.RunInstallerAction(installerAction);
            return;
        }

        if (args.Any(argument => argument.StartsWith("chrome-extension://", StringComparison.Ordinal)))
        {
            if (args.Contains(BrowserNativeHost.Origin))
            {
                BrowserNativeHost.RunAsync().GetAwaiter().GetResult();
            }

            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.System);

        if (args.Contains("--configure-browser"))
        {
            BrowserIntegrationSetup.Configure();
            StartupRegistration.RefreshExisting();
            return;
        }

        if (args.Contains("--setup") || args.Contains("--remove-service"))
        {
            ServiceSetup.Execute(remove: args.Contains("--remove-service"));
            return;
        }

        using Mutex mutex = new(true, "Local\\Pulso.App", out bool isFirstInstance);

        if (!isFirstInstance)
        {
            return;
        }

        Application.Run(new TrayContext(args.Contains("--settings"), args.Contains("--minimized")));
    }
}
