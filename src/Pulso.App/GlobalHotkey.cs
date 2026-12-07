using System.Runtime.InteropServices;

namespace Pulso.App;

internal sealed class GlobalHotkey : NativeWindow, IDisposable
{
    private readonly Action toggle;
    public bool Registered { get; }
    public int Error { get; }

    public GlobalHotkey(Action toggle)
    {
        this.toggle = toggle;
        CreateHandle(new CreateParams { Caption = "Pulse — atalhos", Parent = new IntPtr(-3) });
        Registered = NativeMethods.RegisterHotKey(Handle, 1, 0x4000 | 0x2 | 0x1, (uint)Keys.F10);
        Error = Registered ? 0 : Marshal.GetLastWin32Error();
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312 && message.WParam == new IntPtr(1))
        {
            toggle();
            return;
        }
        base.WndProc(ref message);
    }

    public void Dispose()
    {
        if (Registered)
        {
            NativeMethods.UnregisterHotKey(Handle, 1);
        }
        DestroyHandle();
    }
}
