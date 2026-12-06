using System.Diagnostics;

namespace Pulso.App;

internal sealed class BrowserSetupForm : Form
{
    public BrowserSetupForm(string extensionDirectory)
    {
        Text = "Pulse — instalar extensão de vídeo";
        ClientSize = new Size(600, 420);
        MinimumSize = new Size(560, 400);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 1,
            AutoScroll = true
        };
        Controls.Add(layout);
        layout.Controls.Add(new Label
        {
            Text = "Extensão pronta para instalar",
            AutoSize = true,
            Font = new Font("Segoe UI", 15, FontStyle.Bold)
        });
        layout.Controls.Add(new Label
        {
            Text = "Escolha o navegador para abrir sua página de extensões:",
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 8)
        });

        Label result = new() { AutoSize = true, MaximumSize = new Size(550, 0) };
        FlowLayoutPanel browsers = new() { AutoSize = true, Dock = DockStyle.Top };
        foreach (BrowserInstallation browser in BrowserLauncher.FindInstalled())
        {
            Button button = new() { Text = "Abrir " + browser.Name, AutoSize = true };
            button.Click += (_, _) =>
            {
                try
                {
                    BrowserLauncher.OpenExtensions(browser);
                    result.Text = "Página aberta. Conclua o carregamento da extensão no navegador e recarregue o vídeo.";
                }
                catch (Exception exception) when (exception is IOException or System.ComponentModel.Win32Exception)
                {
                    result.Text = "Não foi possível abrir o navegador: " + exception.Message;
                }
            };
            browsers.Controls.Add(button);
        }
        if (browsers.Controls.Count == 0)
        {
            result.Text = "Chrome e Edge não foram encontrados. Abra chrome://extensions ou edge://extensions manualmente, se usar uma instalação portátil.";
        }
        layout.Controls.Add(browsers);
        layout.Controls.Add(new Label
        {
            Text = "1. Ative Modo de desenvolvedor.\n2. Clique em Carregar sem compactação.\n3. Selecione a pasta abaixo e recarregue a aba do vídeo.\n\nJá instalada? Clique em Recarregar na extensão para atualizar FPS e frametime.",
            AutoSize = true,
            Margin = new Padding(0, 16, 0, 10)
        });
        TextBox folder = new() { Text = extensionDirectory, ReadOnly = true, Dock = DockStyle.Top };
        layout.Controls.Add(folder);
        FlowLayoutPanel actions = new() { AutoSize = true, Dock = DockStyle.Top };
        Button copy = new() { Text = "Copiar caminho da pasta", AutoSize = true };
        copy.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(extensionDirectory);
                result.Text = "Caminho copiado. Cole-o na seleção de pasta do navegador.";
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                result.Text = "A área de transferência está ocupada. Você também pode selecionar e copiar o caminho acima.";
            }
        };
        Button open = new() { Text = "Abrir pasta", AutoSize = true };
        open.Click += (_, _) =>
        {
            try
            {
                using Process? process = Process.Start(new ProcessStartInfo("explorer.exe")
                {
                    UseShellExecute = true,
                    Arguments = $"\"{extensionDirectory}\""
                });
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                result.Text = "Não foi possível abrir a pasta: " + exception.Message;
            }
        };
        actions.Controls.Add(copy);
        actions.Controls.Add(open);
        layout.Controls.Add(actions);
        layout.Controls.Add(new Label
        {
            Text = "O pacote atual é local, ainda não publicado nas lojas. O carregamento e as permissões são confirmados no navegador.",
            AutoSize = true,
            MaximumSize = new Size(550, 0),
            Margin = new Padding(0, 14, 0, 10)
        });
        layout.Controls.Add(result);
        Shown += (_, _) => ApplyTheme();
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        SystemTheme.Apply(this, Application.SystemColorMode == SystemColorMode.Dark && !SystemInformation.HighContrast);
    }
}
