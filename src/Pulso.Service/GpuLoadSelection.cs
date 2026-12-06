namespace Pulso.Service;

internal static class GpuLoadSelection
{
    public static double? Read(IEnumerable<(string Name, double? Value)> sensors)
    {
        (string Name, double? Value)[] valid = sensors
            .Where(sensor => sensor.Value is >= 0 and <= 100 && double.IsFinite(sensor.Value.Value)).ToArray();
        double? core = valid.FirstOrDefault(sensor => sensor.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase)).Value;
        if (core.HasValue)
        {
            return core;
        }

        // Integrated adapters can expose individual D3D engines instead of GPU Core.
        return valid.Where(sensor => sensor.Name.StartsWith("D3D ", StringComparison.OrdinalIgnoreCase))
            .Select(sensor => sensor.Value).DefaultIfEmpty(null).Max();
    }
}
