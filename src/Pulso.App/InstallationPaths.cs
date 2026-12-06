namespace Pulso.App;

internal static class InstallationPaths
{
    public static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Prbov");

    public static string Collector => Path.Combine(Root, "Collector");
    public static string CollectorExecutable => Path.Combine(Collector, "Pulso.Service.exe");
}
