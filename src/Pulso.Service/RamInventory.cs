using System.Management;

namespace Pulso.Service;

internal sealed record RamInventory(string Name, int[] ConfiguredSpeedsMtps)
{
    public static RamInventory Read()
    {
        try
        {
            using ManagementObjectSearcher search = new(new ManagementScope("root\\CIMV2"),
                new ObjectQuery("SELECT Manufacturer, PartNumber, ConfiguredClockSpeed FROM Win32_PhysicalMemory"),
                new System.Management.EnumerationOptions { Timeout = TimeSpan.FromSeconds(2) });
            using ManagementObjectCollection devices = search.Get();
            List<string> names = new();
            List<int> speeds = new();
            foreach (ManagementObject device in devices)
            {
                using (device)
                {
                    string manufacturer = (device["Manufacturer"] as string ?? "").Trim();
                    string part = (device["PartNumber"] as string ?? "").Trim();
                    string name = (manufacturer + " " + part).Trim();
                    if (name.Length > 0)
                    {
                        names.Add(name);
                    }
                    int configured = Convert.ToInt32(device["ConfiguredClockSpeed"] ?? 0);
                    if (configured > 0 && configured != ushort.MaxValue)
                    {
                        speeds.Add(configured);
                    }
                }
            }
            return new RamInventory(names.Count > 0 ? string.Join(" + ", names.Distinct()) : "RAM",
                speeds.Distinct().Order().ToArray());
        }
        catch (Exception exception) when (exception is ManagementException or UnauthorizedAccessException or
            System.Runtime.InteropServices.COMException or InvalidOperationException)
        {
            return new RamInventory("RAM", []);
        }
    }
}
