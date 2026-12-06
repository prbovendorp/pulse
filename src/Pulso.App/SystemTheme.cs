using System.Runtime.InteropServices;

namespace Pulso.App;

internal static class SystemTheme
{
    public static void Apply(Form form, bool dark)
    {
        Color surface = dark ? Color.FromArgb(14, 24, 36) : Color.FromArgb(242, 246, 250);
        Color card = dark ? Color.FromArgb(22, 34, 48) : Color.White;
        Color input = dark ? Color.FromArgb(29, 44, 60) : Color.FromArgb(248, 250, 253);
        Color text = dark ? Color.FromArgb(238, 240, 243) : Color.FromArgb(24, 28, 33);
        if (SystemInformation.HighContrast)
        {
            surface = SystemColors.Control;
            card = surface;
            input = SystemColors.Window;
            text = SystemColors.ControlText;
        }

        void ApplyControl(Control control, Color parentSurface)
        {
            Color background = control is PulseCard ? card : parentSurface;
            control.BackColor = control is TextBoxBase or ListBox or ComboBox or NumericUpDown ? input : background;
            control.ForeColor = text;
            if (control is Button button)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = dark ? Color.FromArgb(72, 96, 118) : Color.FromArgb(181, 195, 209);
                if (button.Tag as string == "selected")
                {
                    button.BackColor = dark ? Color.FromArgb(26, 65, 83) : Color.FromArgb(213, 239, 250);
                    button.ForeColor = SystemInformation.HighContrast ? text : dark ? PulseDrawing.Cyan : Color.FromArgb(0, 91, 124);
                }
            }
            foreach (Control child in control.Controls) ApplyControl(child, background);
            control.Invalidate();
        }

        ApplyControl(form, surface);
        if (form.IsHandleCreated)
        {
            int enabled = dark ? 1 : 0;
            DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
