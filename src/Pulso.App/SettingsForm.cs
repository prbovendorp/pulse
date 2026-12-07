using Microsoft.Win32;
using Pulso.Contracts;

namespace Pulso.App;

internal sealed class SettingsForm : Form
{
    private readonly AppSettings settings;
    private readonly Action apply;
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private readonly TextBox status = new() { ReadOnly = true, Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    private readonly CheckedListBox gpuSelector = new() { Dock = DockStyle.Top, Height = 140, CheckOnClick = true, IntegralHeight = false };
    private bool updating;
    private CheckBox? backgroundMode;
    private readonly TableLayoutPanel nameEditors = new() { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2 };
    private readonly ToolTip detectedNameTip = new();
    private TelemetrySnapshot? detectedComponents;
    private string? nameSignature;
    private readonly Func<long>? requestHardwareRefresh;
    private readonly Button reread = new() { Text = "Reler componentes do PC", AutoSize = true };
    private long pendingRefresh;
    private DateTimeOffset refreshStarted;
    private readonly OverlayPreview preview;
    private readonly Label previewCaption = new() { Text = "Dados ilustrativos", AutoSize = true };
    private readonly Label connection = new() { Text = "Conectando ao coletor…", AutoSize = true };
    private readonly TableLayoutPanel peaks = new() { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 3 };
    private readonly Panel peakScroll = new() { Dock = DockStyle.Top, AutoScroll = true, Height = 126 };
    private readonly List<Button> navigation = new();
    private string peakSignature = "";
    private readonly Label thermalStatus = new() { AutoSize = true, Dock = DockStyle.Top, MaximumSize = new Size(350, 0), AccessibleName = "Estado da limitação térmica" };
    private TelemetrySnapshot? latestSnapshot;

    public SettingsForm(AppSettings settings, Icon icon, Action apply, Func<long>? requestHardwareRefresh = null)
    {
        this.settings = settings;
        this.apply = apply;
        this.requestHardwareRefresh = requestHardwareRefresh;
        Text = "Pulse — configurações";
        Icon = icon;
        ClientSize = new Size(1280, 920);
        MinimumSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;

        TableLayoutPanel root = new() { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        Controls.Add(root);
        root.Controls.Add(new PulseHeader(icon));

        TableLayoutPanel body = new() { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 164));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        root.Controls.Add(body);
        FlowLayoutPanel sidebar = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        body.Controls.Add(sidebar);

        TabControl tabs = new PulsePages
        {
            Dock = DockStyle.Fill,
            Appearance = TabAppearance.FlatButtons,
            ItemSize = new Size(0, 1),
            SizeMode = TabSizeMode.Fixed,
            Multiline = false
        };
        body.Controls.Add(tabs);
        TableLayoutPanel appearance = AddPage(tabs, "Aparência");
        TableLayoutPanel componentPage = AddPage(tabs, "Componentes");
        TableLayoutPanel systemPage = AddPage(tabs, "Funcionamento");
        foreach (string section in new[] { "Aparência", "Componentes", "Funcionamento" })
        {
            int index = navigation.Count;
            Button button = new PulseNavigationButton(index)
            {
                Text = section,
                Width = 154,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Margin = new Padding(0, 0, 0, 10),
                Tag = index == 0 ? "selected" : ""
            };
            button.Click += (_, _) =>
            {
                tabs.SelectedIndex = index;
                for (int item = 0; item < navigation.Count; item++)
                {
                    navigation[item].Tag = item == index ? "selected" : "";
                }
                ApplySystemTheme();
            };
            navigation.Add(button);
            sidebar.Controls.Add(button);
        }
        tabs.SelectedIndexChanged += (_, _) =>
        {
            for (int index = 0; index < navigation.Count; index++)
            {
                navigation[index].Tag = index == tabs.SelectedIndex ? "selected" : "";
            }
            ApplySystemTheme();
        };
        sidebar.Controls.Add(new Label { Text = "Pulse " + typeof(SettingsForm).Assembly.GetName().Version?.ToString(3), AutoSize = true, Margin = new Padding(10, 26, 0, 8) });
        connection.MaximumSize = new Size(150, 0);
        sidebar.Controls.Add(connection);

        Panel rightScroll = new() { Dock = DockStyle.Fill, AutoScroll = true };
        TableLayoutPanel right = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, RowCount = 3, Padding = new Padding(12, 2, 0, 0) };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightScroll.Controls.Add(right);
        rightScroll.SizeChanged += (_, _) => right.MaximumSize = new Size(rightScroll.ClientSize.Width, 0);
        body.Controls.Add(rightScroll);
        PulseCard previewCard = new() { Dock = DockStyle.Top, AutoSize = false, Height = 360, RowCount = 3 };
        previewCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        previewCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        previewCard.Controls.Add(Heading("Prévia do overlay", 16));
        previewCard.Controls.Add(previewCaption);
        preview = new OverlayPreview(settings);
        previewCard.Controls.Add(preview);
        right.Controls.Add(previewCard);

        PulseCard peakCard = new() { Dock = DockStyle.Top, AutoSize = true, RowCount = 3 };
        peakCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        peakCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        peakCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        peakCard.Controls.Add(Heading("Recordes de telemetria", 15));
        peakScroll.Controls.Add(peaks);
        peakCard.Controls.Add(peakScroll);
        peaks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        peaks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19));
        peaks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        peakCard.Controls.Add(new Label
        {
            Text = "Novo pico substitui o registro anterior. Consumo do pacote/placa em W; uso de memória em GB. Sensores ausentes: —.",
            AutoSize = true,
            MaximumSize = new Size(350, 0),
            Margin = new Padding(0, 8, 0, 0)
        });
        right.Controls.Add(peakCard);
        TableLayoutPanel thermalCard = AddCard(right, "Limitação térmica");
        AddWide(thermalCard, thermalStatus);
        AddNote(thermalCard, "Sinal explícito do sensor/driver. — indica leitura indisponível. O primeiro sinal fica salvo mesmo em segundo plano; não há log contínuo. Temperatura alta sozinha não comprova limitação.");
        TableLayoutPanel intervalCard = AddCard(right, "Atualização dos sensores");
        AddNumber(intervalCard, "A cada (s)", settings.UpdateIntervalMs / 1000m, 0.5m, 5, 0.5m,
            value => settings.UpdateIntervalMs = (int)(value * 1000), 1, "Atualizar dados a cada (s)");

        AddWide(appearance, Heading("Aparência", 22));
        AddNote(appearance, "Seu monitor, do seu jeito.");
        TableLayoutPanel panel = AddCard(appearance, "Identidade");
        TableLayoutPanel components = AddCard(componentPage, "Nomes e componentes");
        TableLayoutPanel system = AddCard(systemPage, "Funcionamento");

        TextBox title = new() { Text = settings.OverlayTitle, MaxLength = 80, Dock = DockStyle.Top, PlaceholderText = "Título opcional" };
        title.TextChanged += (_, _) =>
        {
            settings.OverlayTitle = AppSettings.CleanTitle(title.Text);
            ApplyChanges();
        };
        AddField(panel, "Título do painel", title);
        CheckBox names = new PulseToggle { Text = "Mostrar nomes dos componentes", Checked = settings.ShowComponentNames, AutoSize = true };
        names.CheckedChanged += (_, _) =>
        {
            settings.ShowComponentNames = names.Checked;
            ApplyChanges();
        };
        AddWide(panel, names);
        panel = AddCard(appearance, "Texto e tamanho");
        ComboBox font = new ThemedComboBox { Dock = DockStyle.Top };
        font.Items.AddRange(AppSettings.FontOptions);
        font.SelectedItem = settings.FontFamily;
        font.SelectedIndexChanged += (_, _) =>
        {
            settings.FontFamily = (string)font.SelectedItem!;
            ApplyChanges();
        };
        AddField(panel, "Fonte", font);
        AddSlider(panel, "Escala (%)", settings.OverlayScalePercent, 50, 200,
            value => settings.OverlayScalePercent = value);
        AddNumber(panel, "Tamanho da fonte (pt)", settings.FontSize, 9, 28, 1, value => settings.FontSize = (int)value);
        panel = AddCard(appearance, "Fundo e comportamento");
        AddSlider(panel, "Opacidade (%)", settings.BackgroundOpacity, 20, 85,
            value => settings.BackgroundOpacity = value);
        CheckBox hover = new PulseToggle
        {
            Text = "Ocultar ao aproximar o mouse",
            Checked = settings.HideOnMouseOver,
            AutoSize = true
        };
        hover.CheckedChanged += (_, _) =>
        {
            settings.HideOnMouseOver = hover.Checked;
            ApplyChanges();
        };
        AddWide(panel, hover);
        CheckBox graph = new PulseToggle { Text = "Mostrar gráfico de frametime", Checked = settings.ShowFrameTime, AutoSize = true };
        graph.CheckedChanged += (_, _) =>
        {
            settings.ShowFrameTime = graph.Checked;
            ApplyChanges();
        };
        AddWide(panel, graph);
        AddNote(panel, "Posição: superior esquerdo. Frametime em magenta, últimos 10 segundos.");
        TableLayoutPanel position = AddCard(systemPage, "Posição do overlay");
        ComboBox monitor = new ThemedComboBox { Dock = DockStyle.Top };
        bool refreshingMonitors = false;
        void RefreshMonitors()
        {
            refreshingMonitors = true;
            monitor.Items.Clear();
            monitor.Items.Add("Principal (automático)");
            foreach (Screen screen in Screen.AllScreens)
            {
                monitor.Items.Add(screen.DeviceName);
            }
            monitor.SelectedItem = monitor.Items.Contains(settings.OverlayMonitor)
                ? settings.OverlayMonitor : "Principal (automático)";
            refreshingMonitors = false;
        }
        RefreshMonitors();
        monitor.DropDown += (_, _) => RefreshMonitors();
        monitor.SelectedIndexChanged += (_, _) =>
        {
            if (refreshingMonitors || monitor.SelectedIndex < 0)
            {
                return;
            }
            settings.OverlayMonitor = monitor.SelectedIndex == 0 ? "" : (string)monitor.SelectedItem!;
            ApplyChanges();
        };
        AddField(position, "Monitor do overlay", monitor);
        AddNote(position, "Se a tela escolhida for desconectada, o overlay usa a principal.");

        AddNumber(position, "Margem esquerda (px)", settings.MarginX, 0, 400, 1, value => settings.MarginX = (int)value);
        AddNumber(position, "Margem superior (px)", settings.MarginY, 0, 400, 1, value => settings.MarginY = (int)value);
        AddNote(position, "Ctrl + Alt + F10 mostra ou oculta o overlay.");

        Button restoreAppearance = new() { Text = "Restaurar aparência", AutoSize = true };
        restoreAppearance.Click += (_, _) => RestoreAppearance();
        AddWide(appearance, restoreAppearance);
        AddNote(appearance, "✓ Alterações salvas automaticamente.");
        AddNote(components, "Os nomes vêm do sistema. Edite para usar seus próprios nomes; as alterações são salvas automaticamente.");
        nameEditors.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        nameEditors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddWide(components, nameEditors);
        FlowLayoutPanel nameActions = new() { AutoSize = true, Dock = DockStyle.Top };
        reread.Enabled = requestHardwareRefresh is not null;
        reread.Click += (_, _) =>
        {
            pendingRefresh = this.requestHardwareRefresh?.Invoke() ?? 0;
            refreshStarted = DateTimeOffset.UtcNow;
            reread.Enabled = pendingRefresh == 0;
            status.Text = "Relendo os componentes do computador…";
        };
        Button restoreNames = new() { Text = "Restaurar nomes do sistema", AutoSize = true };
        restoreNames.Click += (_, _) =>
        {
            settings.RestoreComponentNames();
            nameSignature = null;
            UpdateNameEditors(detectedComponents);
            ApplyChanges();
        };
        nameActions.Controls.Add(reread);
        nameActions.Controls.Add(restoreNames);
        AddWide(components, nameActions);
        AddNote(components, "Reler atualiza a detecção e mantém seus nomes. Restaurar remove os nomes personalizados.");
        AddNote(components, "GPUs monitoradas: marque uma ou mais. Sem marcas, a seleção é automática.");
        AddWide(components, gpuSelector);
        gpuSelector.ItemCheck += (_, _) =>
        {
            if (!updating)
            {
                // ItemCheck fires before CheckedItems is updated.
                BeginInvoke(new Action(SaveGpuSelection));
            }
        };
        FlowLayoutPanel selectionButtons = new() { AutoSize = true, Dock = DockStyle.Top };
        Button automatic = new() { Text = "Automática", AutoSize = true };
        automatic.Click += (_, _) => CheckAllGpus(false);
        Button all = new() { Text = "Marcar todas", AutoSize = true };
        all.Click += (_, _) => CheckAllGpus(true);
        selectionButtons.Controls.Add(automatic);
        selectionButtons.Controls.Add(all);
        AddWide(components, selectionButtons);

        CheckBox startup = new PulseToggle { Text = "Iniciar com o Windows", AutoSize = true, Checked = StartupRegistration.IsEnabled() };
        startup.CheckedChanged += (_, _) => SetStartup(startup.Checked);
        AddWide(system, startup);
        CheckBox minimized = new PulseToggle
        {
            Text = "Iniciar na bandeja, sem overlay",
            AutoSize = true,
            Checked = settings.StartMinimized
        };
        minimized.CheckedChanged += (_, _) =>
        {
            settings.StartMinimized = minimized.Checked;
            ApplyChanges();
        };
        AddWide(system, minimized);
        CheckBox hidden = new PulseToggle
        {
            Text = "Monitorar em segundo plano (ocultar overlay)",
            AutoSize = true,
            Checked = !settings.OverlayVisible
        };
        backgroundMode = hidden;
        hidden.CheckedChanged += (_, _) =>
        {
            if (updating)
            {
                return;
            }
            settings.OverlayVisible = !hidden.Checked;
            ApplyChanges();
        };
        AddWide(system, hidden);
        AddNote(system, "Recordes de temperatura, frequência, consumo e memória continuam salvos com o painel oculto. Feche as configurações para manter somente a bandeja.");

        Button install = new() { Text = "Instalar / atualizar coletor…", AutoSize = true };
        install.Click += (_, _) => ServiceSetup.RequestElevation(remove: false);
        AddWide(system, install);
        AddNote(system, "A atualização do coletor requer administrador. O overlay continua sem privilégios.");
        Button browser = new() { Text = "Instalar extensão de vídeo (Chrome / Edge)…", AutoSize = true };
        browser.Click += (_, _) => BrowserIntegrationSetup.ShowInstructions();
        AddWide(system, browser);
        status.Height = 120;
        status.Dock = DockStyle.Top;
        AddWide(system, status);
        root.Controls.Add(new Label { Text = "Fechar ou minimizar recolhe para a bandeja. Para encerrar, use Sair na bandeja.", AutoSize = true });

        FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
            {
                Hide();
            }
        };
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        ApplySystemTheme();
        preview.RefreshPreview(null);
        UpdatePeaks();
        Shown += (_, _) =>
        {
            Rectangle available = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min(MinimumSize.Width, available.Width - 24),
                Math.Min(MinimumSize.Height, available.Height - 24));
            Size = new Size(Math.Min(Width, available.Width - 24), Math.Min(Height, available.Height - 24));
        };
    }

    private static Label Heading(string text, float size)
    {
        return new Label
        {
            Text = text,
            Font = new Font("Segoe UI", size, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
    }

    private static TableLayoutPanel AddCard(TableLayoutPanel parent, string title)
    {
        PulseCard card = new();
        card.Controls.Add(Heading(title, 12));
        TableLayoutPanel content = new() { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.Controls.Add(content);
        parent.SizeChanged += (_, _) =>
        {
            int width = Math.Max(180, parent.ClientSize.Width - parent.Padding.Horizontal - 8);
            card.MaximumSize = new Size(width, 0);
            content.MaximumSize = new Size(Math.Max(140, width - card.Padding.Horizontal), 0);
        };
        if (parent.ColumnCount == 1)
        {
            parent.Controls.Add(card);
        }
        else
        {
            AddWide(parent, card);
        }
        return content;
    }

    private void ApplyChanges()
    {
        apply();
        preview.RefreshPreview(latestSnapshot);
        UpdatePeaks();
        thermalStatus.Text = ResourceRecordsView.BuildThermalText(settings, latestSnapshot);
    }

    private void RestoreAppearance()
    {
        settings.FontFamily = "Bahnschrift";
        settings.FontSize = 13;
        settings.OverlayScalePercent = 100;
        settings.BackgroundOpacity = 55;
        settings.HideOnMouseOver = true;
        settings.ShowFrameTime = true;
        settings.MarginX = 16;
        settings.MarginY = 16;
        IEnumerable<Control> Descendants(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (Control nested in Descendants(child))
                {
                    yield return nested;
                }
            }
        }
        foreach (Control control in Descendants(this))
        {
            if (control is ComboBox combo && control.AccessibleName == "Fonte")
            {
                combo.SelectedItem = settings.FontFamily;
            }
            if (control is TrackBar slider)
            {
                slider.Value = slider.AccessibleName == "Escala (%)" ? 100 : 55;
            }
            if (control is NumericUpDown number)
            {
                number.Value = number.AccessibleName switch
                {
                    "Tamanho da fonte (pt)" => 13,
                    "Margem esquerda (px)" or "Margem superior (px)" => 16,
                    _ => number.Value
                };
            }
            if (control is CheckBox check && (check.Text.Contains("aproximar") || check.Text.Contains("frametime")))
            {
                check.Checked = true;
            }
        }
        ApplyChanges();
    }

    private void UpdatePeaks()
    {
        ResourceRecordRow[] resourceRows = ResourceRecordsView.BuildRows(settings, latestSnapshot);
        string signature = string.Join('|', resourceRows.Select(row => row.Component + row.Maximum + row.RecordedAt)) +
            string.Join('|', settings.PowerPeaks.Values.Concat(settings.MemoryPeaks.Values).Select(peak => peak.Value + ":" + peak.RecordedAt.Ticks)) +
            settings.RamDisplayName + settings.CpuDisplayName + string.Join('|', settings.GpuDisplayNames.Values) +
            string.Join('|', settings.VramDisplayNames.Values) +
            string.Join('|', settings.TemperaturePeaks.Select(item =>
                item.Key + item.Value.Celsius + item.Value.RecordedAt.Ticks)) +
            string.Join('|', settings.FrequencyPeaks.Select(item => item.Key + item.Value.Mhz + item.Value.RecordedAt.Ticks));
        if (peakSignature == signature && peaks.Controls.Count > 0)
        {
            return;
        }
        peakSignature = signature;
        peaks.SuspendLayout();
        foreach (Control control in peaks.Controls.Cast<Control>().ToArray())
        {
            control.Dispose();
        }
        peaks.Controls.Clear();
        peaks.RowCount = 0;
        void AddCell(string text, int column, int row)
        {
            peaks.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 8, 8),
                Font = new Font("Segoe UI", 9)
            }, column, row);
        }
        AddCell("Componente", 0, 0);
        AddCell("Máxima", 1, 0);
        AddCell("Registrada em", 2, 0);
        int row = 1;
        foreach ((string key, TemperaturePeak peak) in settings.TemperaturePeaks)
        {
            string? customName = key.StartsWith("cpu:", StringComparison.Ordinal) ? settings.CpuDisplayName :
                settings.GpuDisplayNames.FirstOrDefault(item => key.StartsWith("gpu:" + item.Key + ":", StringComparison.Ordinal)).Value;
            AddCell(AppSettings.DisplayName(customName, peak.ComponentName), 0, row);
            AddCell($"{peak.Celsius:0.0} °C", 1, row);
            AddCell(peak.RecordedAt.ToLocalTime().ToString("dd/MM/yyyy\nHH:mm:ss"), 2, row);
            row++;
        }
        foreach ((string key, FrequencyPeak peak) in settings.FrequencyPeaks)
        {
            string? customName = key.StartsWith("cpu:", StringComparison.Ordinal) ? settings.CpuDisplayName :
                key.StartsWith("vram:", StringComparison.Ordinal)
                    ? settings.VramDisplayNames.FirstOrDefault(item => key.StartsWith("vram:" + item.Key + ":", StringComparison.Ordinal)).Value
                    : settings.GpuDisplayNames.FirstOrDefault(item => key.StartsWith("gpu:" + item.Key + ":", StringComparison.Ordinal)).Value;
            AddCell(AppSettings.DisplayName(customName, peak.ComponentName), 0, row);
            AddCell($"{peak.Mhz:0.0} MHz", 1, row);
            AddCell(peak.RecordedAt.ToLocalTime().ToString("dd/MM/yyyy\nHH:mm:ss"), 2, row);
            row++;
        }
        foreach (ResourceRecordRow resource in resourceRows)
        {
            AddCell(resource.Component, 0, row);
            AddCell(resource.Maximum, 1, row);
            AddCell(resource.RecordedAt, 2, row);
            row++;
        }
        if (row == 1)
        {
            AddCell("Aguardando leituras dos sensores", 0, 1);
            peaks.SetColumnSpan(peaks.Controls[^1], 3);
        }
        peaks.RowCount = row + 1;
        peakScroll.Height = Math.Clamp(32 + (settings.TemperaturePeaks.Count + settings.FrequencyPeaks.Count + resourceRows.Length) * 64, 75, 300);
        peaks.ResumeLayout(true);
        ApplySystemTheme();
    }

    private void AddSlider(TableLayoutPanel layout, string label, int value, int minimum, int maximum, Action<int> update)
    {
        TableLayoutPanel row = new() { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
        TrackBar slider = new()
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            TickStyle = TickStyle.None,
            Dock = DockStyle.Fill,
            Height = 32,
            AccessibleName = label
        };
        Label amount = new() { Text = value + "%", AutoSize = true, Anchor = AnchorStyles.Left };
        slider.ValueChanged += (_, _) =>
        {
            amount.Text = slider.Value + "%";
            update(slider.Value);
            ApplyChanges();
        };
        row.Controls.Add(slider);
        row.Controls.Add(amount);
        AddField(layout, label, row);
    }

    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private static TableLayoutPanel AddPage(TabControl tabs, string name)
    {
        TabPage page = new(name);
        tabs.TabPages.Add(page);
        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(4, 0, 8, 0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.AutoScroll = true;
        page.Controls.Add(layout);
        page.SizeChanged += (_, _) =>
        {
            layout.MaximumSize = new Size(Math.Max(180, page.ClientSize.Width - 4), 0);
        };
        return layout;
    }

    private static void AddField(TableLayoutPanel layout, string label, Control input)
    {
        int row = layout.RowCount++;
        layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 5, 8, 6) }, 0, row);
        input.Margin = new Padding(0, 3, 0, 3);
        input.AccessibleName = label;
        layout.Controls.Add(input, 1, row);
    }

    private void AddNumber(TableLayoutPanel layout, string label, decimal value, decimal minimum, decimal maximum,
        decimal increment, Action<decimal> update, int decimalPlaces = 0, string? accessibleName = null)
    {
        NumericUpDown input = new()
        {
            Minimum = minimum,
            Maximum = maximum,
            Increment = increment,
            DecimalPlaces = decimalPlaces,
            Value = value,
            Width = 110
        };
        input.ValueChanged += (_, _) =>
        {
            update(input.Value);
            ApplyChanges();
        };
        AddField(layout, label, input);
        input.AccessibleName = accessibleName ?? label;
    }

    private static void AddWide(TableLayoutPanel layout, Control control)
    {
        int row = layout.RowCount++;
        control.Margin = new Padding(0, 4, 0, 4);
        layout.Controls.Add(control, 0, row);
        layout.SetColumnSpan(control, Math.Min(2, layout.ColumnCount));
    }

    private static void AddNote(TableLayoutPanel layout, string text)
    {
        Label note = new() { Text = text, AutoSize = true, MaximumSize = new Size(340, 0) };
        layout.SizeChanged += (_, _) => note.MaximumSize = new Size(Math.Max(140, layout.ClientSize.Width - 8), 0);
        AddWide(layout, note);
    }

    private void CheckAllGpus(bool check)
    {
        updating = true;
        for (int index = 0; index < gpuSelector.Items.Count; index++)
        {
            gpuSelector.SetItemChecked(index, check);
        }
        updating = false;
        SaveGpuSelection();
    }

    private void SaveGpuSelection()
    {
        if (IsDisposed)
        {
            return;
        }
        settings.GpuIds = gpuSelector.CheckedItems.Cast<GpuChoice>().Select(gpu => gpu.Id).ToArray();
        settings.GpuId = settings.GpuIds.FirstOrDefault();
        ApplyChanges();
    }

    public void UpdateStatus(TelemetrySnapshot? snapshot, string connectionStatus)
    {
        updating = true;
        if (backgroundMode is not null)
        {
            backgroundMode.Checked = !settings.OverlayVisible;
        }
        updating = false;
        latestSnapshot = snapshot;
        thermalStatus.Text = ResourceRecordsView.BuildThermalText(settings, snapshot);
        connection.Text = connectionStatus;
        previewCaption.Text = snapshot is null ? "Dados ilustrativos" : "Dados ao vivo";
        if (Visible)
        {
            preview.RefreshPreview(snapshot);
        }
        UpdatePeaks();
        status.Text = connectionStatus;
        if (snapshot is not null)
        {
            status.Text += $"\r\n{snapshot.CpuName}\r\n{snapshot.FpsStatus}";
            if (snapshot.SensorWarning is not null) status.Text += $"\r\n{snapshot.SensorWarning}";
        }

        if (pendingRefresh > 0)
        {
            if (snapshot?.HardwareRefreshToken == pendingRefresh)
            {
                pendingRefresh = 0;
                reread.Enabled = true;
                nameSignature = null;
            }
            else if (DateTimeOffset.UtcNow - refreshStarted > TimeSpan.FromSeconds(15))
            {
                pendingRefresh = 0;
                reread.Enabled = true;
                status.Text += "\r\nA releitura não foi confirmada. Verifique se o coletor foi atualizado.";
            }
            else
            {
                status.Text += "\r\nRelendo componentes…";
            }
        }
        UpdateNameEditors(snapshot);

        GpuDevice[] gpus = snapshot?.Gpus ?? [];
        if (gpus.Length == 0)
        {
            return;
        }
        string signature = string.Join('|', gpus.Select(gpu => gpu.Id + gpu.Name));
        if (gpuSelector.Tag as string == signature)
        {
            return;
        }

        updating = true;
        gpuSelector.Items.Clear();
        foreach (GpuDevice gpu in gpus)
        {
            gpuSelector.Items.Add(new GpuChoice(gpu.Id, gpu.Name), settings.GpuIds.Contains(gpu.Id));
        }
        gpuSelector.Tag = signature;
        updating = false;
    }

    private void UpdateNameEditors(TelemetrySnapshot? snapshot)
    {
        if (snapshot is null || (snapshot.CpuName == "CPU" && snapshot.Gpus.Length == 0))
        {
            return;
        }
        detectedComponents = snapshot;
        string signature = snapshot.CpuName + "|" + snapshot.RamName + "|" +
            string.Join('|', snapshot.Gpus.Select(gpu => gpu.Id + gpu.Name));
        if (nameSignature == signature)
        {
            return;
        }
        nameSignature = signature;
        nameEditors.SuspendLayout();
        foreach (Control control in nameEditors.Controls.Cast<Control>().ToArray())
        {
            control.Dispose();
        }
        nameEditors.Controls.Clear();
        nameEditors.RowCount = 0;
        AddNameEditor("CPU", "Nome da CPU", snapshot.CpuName, settings.CpuDisplayName,
            value => settings.CpuDisplayName = value);
        AddNameEditor("RAM", "Nome da RAM", snapshot.RamName, settings.RamDisplayName,
            value => settings.RamDisplayName = value);
        for (int index = 0; index < snapshot.Gpus.Length; index++)
        {
            GpuDevice gpu = snapshot.Gpus[index];
            int number = index + 1;
            AddNameEditor($"GPU {number}", $"Nome da GPU {number}", gpu.Name,
                settings.GpuDisplayNames.GetValueOrDefault(gpu.Id), value => settings.GpuDisplayNames[gpu.Id] = value);
            AddNameEditor($"VRAM {number}", $"Nome da VRAM {number}", "VRAM",
                settings.VramDisplayNames.GetValueOrDefault(gpu.Id), value => settings.VramDisplayNames[gpu.Id] = value);
        }
        nameEditors.ResumeLayout(performLayout: true);
        SystemTheme.Apply(this, Application.SystemColorMode == SystemColorMode.Dark && !SystemInformation.HighContrast);
    }

    private void AddNameEditor(string label, string accessibleName, string detectedName, string? customName, Action<string> update)
    {
        TextBox input = new()
        {
            Text = AppSettings.DisplayName(customName, detectedName),
            MaxLength = 80,
            Dock = DockStyle.Top
        };
        detectedNameTip.SetToolTip(input, "Nome detectado: " + detectedName);
        input.TextChanged += (_, _) =>
        {
            update(AppSettings.CleanTitle(input.Text));
            ApplyChanges();
        };
        AddField(nameEditors, label, input);
        input.AccessibleName = accessibleName;
    }

    private void SetStartup(bool enabled)
    {
        try
        {
            StartupRegistration.SetEnabled(enabled);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            MessageBox.Show(this, exception.Message, "Não foi possível alterar a inicialização");
        }
    }

    private void ApplySystemTheme()
    {
        Application.SetColorMode(SystemColorMode.System);
        bool dark = Application.SystemColorMode == SystemColorMode.Dark && !SystemInformation.HighContrast;
        SystemTheme.Apply(this, dark);
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            try
            {
                BeginInvoke(new Action(() => { if (!IsDisposed) ApplySystemTheme(); }));
            }
            catch (InvalidOperationException) { }
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplySystemTheme();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            detectedNameTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed record GpuChoice(string Id, string Name)
    {
        public override string ToString() => Name;
    }
}
