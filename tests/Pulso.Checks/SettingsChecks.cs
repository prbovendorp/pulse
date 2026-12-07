using Pulso.App;
using Pulso.Contracts;
using System.Runtime.InteropServices;

internal static class SettingsChecks
{
    public static void Run()
    {
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                using Icon icon = new(Path.GetFullPath("assets/Pulso.ico"));
                AppSettings settings = new();
                int applications = 0;
                using SettingsForm form = new(settings, icon, () => applications++, () => 42);
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-4000, -4000);
                form.ShowInTaskbar = false;
                _ = form.Handle;
                SetWindowLongPtr(form.Handle, -20, new IntPtr(GetWindowLongPtr(form.Handle, -20).ToInt64() | 0x08000000));
                form.Show();
                Application.DoEvents();
                form.UpdateStatus(new TelemetrySnapshot
                {
                    CollectorRevision = 2,
                    Gpus = [new("gpu1", "NVIDIA GeForce RTX 3060"), new("gpu2", "Intel Iris Xe")]
                }, "Coletor conectado");

                Control[] controls = Descendants(form).ToArray();
                NumericUpDown interval = controls.OfType<NumericUpDown>().Single(control => control.AccessibleName == "Atualizar dados a cada (s)");
                interval.Value = 0.5m;
                if (settings.UpdateIntervalMs != 500) throw new InvalidOperationException("Intervalo mínimo não chegou às configurações.");
                interval.Value = 5;
                if (settings.UpdateIntervalMs != 5000) throw new InvalidOperationException("Intervalo máximo não chegou às configurações.");
                TextBox title = controls.OfType<TextBox>().Single(control => control.AccessibleName == "Título do painel");
                title.Text = "Minha estação";
                if (settings.OverlayTitle != title.Text) throw new InvalidOperationException("Título não foi aplicado.");

                TabControl tabs = controls.OfType<TabControl>().Single();
                CheckedListBox gpuList = controls.OfType<CheckedListBox>().Single();
                gpuList.SetItemChecked(0, true);
                gpuList.SetItemChecked(1, true);
                Application.DoEvents();
                if (!settings.GpuIds.SequenceEqual(new[] { "gpu1", "gpu2" }))
                {
                    throw new InvalidOperationException("A seleção simultânea de GPUs não chegou às configurações.");
                }
                CheckBox names = controls.OfType<CheckBox>().Single(control => control.Text == "Mostrar nomes dos componentes");
                names.Checked = true;
                if (!settings.ShowComponentNames)
                {
                    throw new InvalidOperationException("O botão de nomes dos componentes não foi aplicado.");
                }
                TextBox cpuName = controls.OfType<TextBox>().Single(control => control.AccessibleName == "Nome da CPU");
                TextBox gpuName = controls.OfType<TextBox>().Single(control => control.AccessibleName == "Nome da GPU 1");
                cpuName.Text = "Meu processador";
                gpuName.Text = "Minha placa";
                if (settings.CpuDisplayName != cpuName.Text || settings.GpuDisplayNames["gpu1"] != gpuName.Text)
                {
                    throw new InvalidOperationException("Os editores de nomes não salvaram as alterações.");
                }
                tabs.SelectedIndex = 1;
                Application.DoEvents();
                controls.OfType<Button>().Single(button => button.Text == "Reler componentes do PC").PerformClick();
                form.UpdateStatus(new TelemetrySnapshot
                {
                    CollectorRevision = 3,
                    HardwareRefreshToken = 42,
                    CpuName = "CPU redetectada",
                    Gpus = [new("gpu1", "GPU redetectada"), new("gpu2", "Intel Iris Xe")]
                }, "Coletor conectado");
                if (settings.CpuDisplayName != "Meu processador")
                {
                    throw new InvalidOperationException("Reler não deve apagar nomes personalizados.");
                }
                Descendants(form).OfType<Button>().Single(button => button.Text == "Restaurar nomes do sistema").PerformClick();
                if (settings.CpuDisplayName != "" || settings.GpuDisplayNames.Count != 0)
                {
                    throw new InvalidOperationException("Restaurar não removeu os nomes personalizados.");
                }
                string reminderAddress = "midgardbarbershop" + "@gmail.com";
                if (controls.Any(control => control.Text.Contains(reminderAddress)))
                {
                    throw new InvalidOperationException("Um lembrete de código apareceu na interface.");
                }
                foreach (bool dark in new[] { false, true })
                {
                    Application.SetColorMode(dark ? SystemColorMode.Dark : SystemColorMode.Classic);
                    SystemTheme.Apply(form, dark);
                    form.CreateControl();
                    tabs.SelectedIndex = 0;
                    form.PerformLayout();
                    Application.DoEvents();
                    using Bitmap bitmap = new(form.Width, form.Height);
                    form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.GetFullPath($"artifacts/settings-{(dark ? "dark" : "light")}.png"), System.Drawing.Imaging.ImageFormat.Png);
                    tabs.SelectedIndex = 1;
                    form.PerformLayout();
                    Application.DoEvents();
                    form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(Path.GetFullPath($"artifacts/components-{(dark ? "dark" : "light")}.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                if (applications < 3) throw new InvalidOperationException("As alterações não foram aplicadas imediatamente.");
                AppSettings designSettings = new()
                {
                    OverlayTitle = "Minha estação",
                    ShowComponentNames = true,
                    CpuDisplayName = "Core i7-12700H",
                    GpuDisplayNames = new() { ["preview"] = "RTX 3060" }
                };
                TelemetrySnapshot designData = OverlayPreview.IllustrativeData() with
                {
                    CpuPowerWatts = 54,
                    CpuThermalThrottling = null,
                    Gpus = [new("preview", "RTX 3060")],
                    GpuReadings = [new("preview", "RTX 3060", 57, 1702, 1.5, 6, 7001, 68, 120, false)]
                };
                TemperatureRecords.Update(designSettings, designData with
                {
                    Timestamp = new DateTimeOffset(2026, 12, 3, 14, 32, 18, TimeSpan.FromHours(-3)),
                    CpuTemperature = 84,
                    GpuReadings = [new("preview", "RTX 3060", 76, 1702, 1.5, 6, 7001, 68, 130, true)]
                });
                using SettingsForm design = new(designSettings, icon, () => { });
                design.StartPosition = FormStartPosition.Manual;
                design.Location = new Point(-4000, -4000);
                design.ShowInTaskbar = false;
                design.Show();
                design.UpdateStatus(designData, "Coletor conectado");
                foreach (bool dark in new[] { true, false })
                {
                    SystemTheme.Apply(design, dark);
                    Application.DoEvents();
                    using Bitmap screenshot = new(design.Width, design.Height);
                    design.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
                    screenshot.Save(Path.GetFullPath($"artifacts/pulse-settings-{(dark ? "dark" : "light")}.png"));
                }
                if (!Descendants(design).OfType<Label>().Any(label => label.Text.Contains("84")))
                {
                    throw new InvalidOperationException("O registro de máximas não apareceu nas configurações.");
                }
                Label[] recordLabels = Descendants(design).OfType<Label>().ToArray();
                if (!recordLabels.Any(label => label.Text.EndsWith(" W")) ||
                    !recordLabels.Any(label => label.Text.EndsWith(" GB")) ||
                    !recordLabels.Single(label => label.AccessibleName == "Estado da limitação térmica").Text.Contains("Primeiro sinal registrado"))
                {
                    throw new InvalidOperationException("Novos recordes e estado térmico devem aparecer nas configurações.");
                }
                Panel recordsScroll = Descendants(design).OfType<Panel>().Single(panel =>
                    panel.GetType() == typeof(Panel) && Descendants(panel).OfType<Label>().Any(label => label.Text.EndsWith(" W")) &&
                    !Descendants(panel).Any(control => control.AccessibleName == "Estado da limitação térmica"));
                Panel rightScroll = Descendants(design).OfType<Panel>().Single(panel =>
                    panel.GetType() == typeof(Panel) && Descendants(panel).Any(control => control.AccessibleName == "Estado da limitação térmica"));
                recordsScroll.AutoScrollPosition = new Point(0, recordsScroll.VerticalScroll.Maximum);
                rightScroll.AutoScrollPosition = new Point(0, rightScroll.VerticalScroll.Maximum);
                Application.DoEvents();
                using (Bitmap resources = new(design.Width, design.Height))
                {
                    design.DrawToBitmap(resources, new Rectangle(Point.Empty, resources.Size));
                    resources.Save(Path.GetFullPath("artifacts/pulse-resources.png"));
                }
                rightScroll.AutoScrollPosition = Point.Empty;
                recordsScroll.AutoScrollPosition = Point.Empty;
                TrackBar scale = Descendants(design).OfType<TrackBar>().Single(control => control.AccessibleName == "Escala (%)");
                scale.Value = 150;
                Descendants(design).OfType<Button>().Single(button => button.Text == "Restaurar aparência").PerformClick();
                if (design.IsDisposed || designSettings.OverlayScalePercent != 100 || scale.Value != 100 ||
                    designSettings.TemperaturePeaks.Count != 2 || designSettings.CpuDisplayName != "Core i7-12700H")
                {
                    throw new InvalidOperationException("Restaurar aparência deve atualizar controles e preservar nomes/máximas.");
                }
                design.Size = design.MinimumSize;
                Application.DoEvents();
                using (Bitmap compact = new(design.Width, design.Height))
                {
                    design.DrawToBitmap(compact, new Rectangle(Point.Empty, compact.Size));
                    compact.Save(Path.GetFullPath("artifacts/pulse-settings-compact.png"));
                }
                Console.WriteLine("OK: Controles de intervalo, título, GPUs e configurações renderizadas em tema claro e escuro.");
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) throw new InvalidOperationException("Falha na página de configurações.", failure);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control descendant in Descendants(child)) yield return descendant;
        }
    }
}
