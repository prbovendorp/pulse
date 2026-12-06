using System.Diagnostics;
using System.IO.Compression;
using System.Security.Principal;
using System.ServiceProcess;
using Microsoft.Win32;
using Pulso.Contracts;

namespace Pulso.App;

// Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
internal static class ServiceSetup
{
    private static string InstallDirectory => InstallationPaths.Collector;

    public static bool IsInstalled()
    {
        using ServiceController service = new(Protocol.ServiceName);

        try
        {
            _ = service.Status;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static void RequestElevation(bool remove)
    {
        try
        {
            ProcessStartInfo start = new(Environment.ProcessPath!)
            {
                UseShellExecute = true,
                Verb = "runas"
            };
            start.ArgumentList.Add(remove ? "--remove-service" : "--setup");
            using Process? process = Process.Start(start);
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            if (exception.NativeErrorCode != 1223)
            {
                MessageBox.Show(exception.Message, "Pulse — configuração do coletor");
            }
        }
    }

    public static void Execute(bool remove)
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();

        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            MessageBox.Show("A configuração do serviço precisa de administrador.", "Pulse");
            return;
        }

        try
        {
            if (!remove && typeof(ServiceSetup).Assembly.GetManifestResourceInfo("Pulso.Service.zip") is null &&
                !File.Exists(InstallationPaths.CollectorExecutable))
            {
                throw new InvalidOperationException("Gere o pacote completo com scripts/build.ps1 antes de instalar.");
            }

            bool installed = IsInstalled();

            if (installed)
            {
                using ServiceController service = new(Protocol.ServiceName);

                if (service.Status != ServiceControllerStatus.Stopped)
                {
                    service.Stop();
                    service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                }
            }

            if (remove)
            {
                if (installed)
                {
                    RunSc("delete", Protocol.ServiceName);
                }

                // Keep files for manual inspection; removal never recursively deletes a computed path.
                MessageBox.Show($"Coletor removido. Arquivos preservados em:\n{InstallDirectory}", "Pulse");
                return;
            }

            Directory.CreateDirectory(InstallDirectory);
            using Stream? archiveStream = typeof(ServiceSetup).Assembly.GetManifestResourceStream("Pulso.Service.zip");
            if (archiveStream is not null)
            {
                using ZipArchive archive = new(archiveStream, ZipArchiveMode.Read);
                archive.ExtractToDirectory(InstallDirectory, overwriteFiles: true);
            }
            string executable = Path.Combine(InstallDirectory, "Pulso.Service.exe");

            ConfigureSensorDriver();

            RunSc(installed ? "config" : "create", Protocol.ServiceName,
                "binPath=", $"\"{executable}\"", "start=", "delayed-auto",
                "obj=", "LocalSystem", "DisplayName=", "Pulse — coletor de hardware");
            RunSc("description", Protocol.ServiceName, "Coleta local de sensores e FPS para o overlay Pulse.");
            RunSc("failure", Protocol.ServiceName, "reset=", "86400", "actions=", "restart/10000/restart/30000/restart/60000");
            RunSc("start", Protocol.ServiceName);
            MessageBox.Show("Coletor configurado. O overlay se conectará automaticamente.\nA janela elevada será encerrada agora.", "Pulse");
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Pulse — falha na configuração", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public static int RunInstallerAction(string action)
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            return 5;
        }

        try
        {
            bool installed = IsInstalled();
            if (action is "--installer-stop-service" or "--installer-uninstall-service")
            {
                if (installed)
                {
                    using ServiceController service = new(Protocol.ServiceName);
                    if (service.Status != ServiceControllerStatus.Stopped)
                    {
                        service.Stop();
                        service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                    }
                    if (action == "--installer-uninstall-service")
                    {
                        RunSc("delete", Protocol.ServiceName);
                    }
                }
                return 0;
            }

            if (action != "--installer-install-service")
            {
                return 87;
            }
            if (!File.Exists(InstallationPaths.CollectorExecutable))
            {
                return 2;
            }

            RunSc(installed ? "config" : "create", Protocol.ServiceName,
                "binPath=", $"\"{InstallationPaths.CollectorExecutable}\"", "start=", "delayed-auto",
                "obj=", "LocalSystem", "DisplayName=", "Pulse — coletor de hardware");
            RunSc("description", Protocol.ServiceName, "Coleta local de sensores e FPS para o overlay Pulse.");
            RunSc("failure", Protocol.ServiceName, "reset=", "86400", "actions=", "restart/10000/restart/30000/restart/60000");
            RunSc("start", Protocol.ServiceName);
            using ServiceController started = new(Protocol.ServiceName);
            started.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
            return 0;
        }
        catch (Exception exception)
        {
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Prbov");
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "installer.log"),
                $"{DateTimeOffset.Now:O} {action}: {exception}\r\n");
            return 1;
        }
    }

    private static void ConfigureSensorDriver()
    {
        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO");

        if (Version.TryParse(key?.GetValue("DisplayVersion") as string, out Version? version) &&
            version >= new Version(2, 0))
        {
            return;
        }

        DialogResult choice = MessageBox.Show(
            "Para ler temperaturas e frequências da CPU, o Pulse usa o driver PawnIO.\n\n" +
            "Abrir o instalador oficial incluído no pacote?\n" +
            "Se escolher Não, o coletor será configurado com os sensores disponíveis sem esse driver.",
            "Pulse — acesso aos sensores", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

        if (choice != DialogResult.Yes)
        {
            return;
        }

        ProcessStartInfo start = new(Path.Combine(InstallDirectory, "PawnIO_setup.exe"))
        {
            UseShellExecute = true
        };
        start.ArgumentList.Add("-install");
        using Process installer = Process.Start(start)!;
        installer.WaitForExit();

        if (installer.ExitCode == 3010)
        {
            MessageBox.Show("O driver solicitou uma reinicialização. Reinicie o Windows quando for conveniente.", "Pulse");
        }
        else if (installer.ExitCode != 0)
        {
            MessageBox.Show($"O driver não foi instalado (código {installer.ExitCode}). Alguns sensores ficarão indisponíveis.", "Pulse");
        }
    }

    private static void RunSc(params string[] arguments)
    {
        ProcessStartInfo start = new(Path.Combine(Environment.SystemDirectory, "sc.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Falha ao configurar serviço ({process.ExitCode}).\n{output}\n{error}");
        }
    }
}
