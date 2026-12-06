namespace Pulso.App;

internal sealed class PulsePages : TabControl
{
    protected override void WndProc(ref Message message)
    {
        // Navigation lives in the sidebar; the native tab strip needs no frame.
        if (message.Msg == 0x1328 && !DesignMode)
        {
            message.Result = new IntPtr(1);
            return;
        }
        base.WndProc(ref message);
    }
}
