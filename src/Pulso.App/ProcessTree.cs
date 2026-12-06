using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pulso.App;

internal static class ProcessTree
{
    internal sealed record Entry(int Id, int ParentId, string Name);

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    public static Dictionary<int, Entry> Read()
    {
        using SafeFileHandle snapshot = CreateToolhelp32Snapshot(2, 0);

        if (snapshot.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        Dictionary<int, Entry> entries = new();
        ProcessEntry entry = new() { Size = (uint)Marshal.SizeOf<ProcessEntry>(), ExeFile = "" };

        if (!Process32First(snapshot, ref entry))
        {
            return entries;
        }

        do
        {
            entries[(int)entry.ProcessId] = new Entry((int)entry.ProcessId, (int)entry.ParentProcessId, entry.ExeFile);
        }
        while (Process32Next(snapshot, ref entry));

        return entries;
    }

    public static int BrowserRoot(int processId, IReadOnlyDictionary<int, Entry> entries)
    {
        if (!entries.TryGetValue(processId, out Entry? entry) || !IsBrowser(entry.Name))
        {
            return 0;
        }

        for (int depth = 0; depth < 16; depth++)
        {
            if (!entries.TryGetValue(entry.ParentId, out Entry? parent) ||
                !parent.Name.Equals(entry.Name, StringComparison.OrdinalIgnoreCase))
            {
                return entry.Id;
            }

            entry = parent;
        }

        return 0;
    }

    public static bool IsBrowser(string name)
    {
        return name.Equals("chrome.exe", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("msedge.exe", StringComparison.OrdinalIgnoreCase);
    }

    public static int FindBrowserAncestor(int processId, IReadOnlyDictionary<int, Entry> entries)
    {
        for (int depth = 0; depth < 16 && entries.TryGetValue(processId, out Entry? entry); depth++)
        {
            int root = BrowserRoot(entry.Id, entries);

            if (root > 0)
            {
                return root;
            }

            processId = entry.ParentId;
        }

        return 0;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public UIntPtr DefaultHeapId;
        public uint ModuleId;
        public uint Threads;
        public uint ParentProcessId;
        public int BasePriority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32First(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32Next(SafeFileHandle snapshot, ref ProcessEntry entry);
}
