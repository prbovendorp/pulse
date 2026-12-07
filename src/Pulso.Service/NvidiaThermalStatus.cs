using System.Globalization;
using System.Runtime.InteropServices;

namespace Pulso.Service;

internal sealed class NvidiaThermalStatus : IDisposable
{
    private readonly IntPtr library;
    private readonly IntPtr[] adapters = new IntPtr[64];
    private readonly ReadPerformanceDecrease? readPerformanceDecrease;
    private readonly int adapterCount;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr QueryInterface(uint functionId);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EnumerateAdapters([Out] IntPtr[] adapters, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ReadPerformanceDecrease(IntPtr adapter, out uint reasons);

    public NvidiaThermalStatus()
    {
        string driverPath = Path.Combine(Environment.SystemDirectory, "nvapi64.dll");
        if (!NativeLibrary.TryLoad(driverPath, out library))
        {
            return;
        }
        if (!NativeLibrary.TryGetExport(library, "nvapi_QueryInterface", out IntPtr address))
        {
            return;
        }
        QueryInterface query = Marshal.GetDelegateForFunctionPointer<QueryInterface>(address);
        IntPtr enumerateAddress = query(0xE5AC921F);
        IntPtr performanceAddress = query(0x7F7F4600);
        if (enumerateAddress == IntPtr.Zero || performanceAddress == IntPtr.Zero)
        {
            return;
        }
        // LibreHardwareMonitor has already initialized NVAPI. Its gpu-nvidia identifiers
        // use this same physical-adapter enumeration, never an NVML ordinal or display number.
        EnumerateAdapters enumerate = Marshal.GetDelegateForFunctionPointer<EnumerateAdapters>(enumerateAddress);
        if (enumerate(adapters, out int count) == 0 && count is >= 0 and <= 64)
        {
            adapterCount = count;
            readPerformanceDecrease = Marshal.GetDelegateForFunctionPointer<ReadPerformanceDecrease>(performanceAddress);
        }
    }

    public bool? Read(string hardwareId)
    {
        const string prefix = "/gpu-nvidia/";
        if (readPerformanceDecrease is null || !hardwareId.StartsWith(prefix, StringComparison.Ordinal) ||
            !int.TryParse(hardwareId.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int index) ||
            index < 0 || index >= adapterCount)
        {
            return null;
        }
        int result = readPerformanceDecrease(adapters[index], out uint reasons);
        return Decode(result, reasons);
    }

    internal static bool? Decode(int result, uint reasons)
    {
        // NVIDIA NVAPI: NV_GPU_PERF_DECREASE_REASON_THERMAL_PROTECTION = 0x1.
        // Power caps, battery operation and other slowdown reasons are not thermal signals.
        return result == 0 ? (reasons & 0x1) != 0 : null;
    }

    public void Dispose()
    {
        if (library != IntPtr.Zero)
        {
            NativeLibrary.Free(library);
        }
    }
}
