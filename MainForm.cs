using System.Diagnostics;
using System.Text.Json;

namespace RxjhSimpleLauncher;

internal sealed class MainForm : Form
{
    private readonly string _configPath = Path.Combine(AppContext.BaseDirectory, "config.json");
    private readonly TextBox _txtRoot = new();
    private readonly TextBox _txtHost = new();
    private readonly NumericUpDown _numPort = new() { Minimum = 1, Maximum = 65535, Value = 1320 };
    private readonly TextBox _txtExtra = new();
    private readonly Label _lblStatus = new() { AutoSize = true, ForeColor = Color.FromArgb(70, 80, 95) };
    private readonly Button _btnStart = new()
    {
        Text = "启动游戏",
        Height = 46,
        Dock = DockStyle.Fill,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(35, 105, 220),
        ForeColor = Color.White,
        Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
        Cursor = Cursors.Hand
    };

    public MainForm()
    {
        Text = "热血江湖登录器";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 340);
        MinimumSize = new Size(700, 360);
        Font = new Font("Microsoft YaHei UI", 10F);

        var config = LoadConfig();
        BuildUi();
        ApplyConfig(config);
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        AddLabel(layout, "客户端目录", 0);
        _txtRoot.Dock = DockStyle.Fill;
        layout.Controls.Add(_txtRoot, 1, 0);
        var browse = new Button { Text = "浏览", Dock = DockStyle.Fill };
        browse.Click += (_, _) => BrowseRoot();
        layout.Controls.Add(browse, 2, 0);

        AddLabel(layout, "服务器 IP", 1);
        _txtHost.Dock = DockStyle.Fill;
        layout.Controls.Add(_txtHost, 1, 1);

        AddLabel(layout, "登录端口", 2);
        _numPort.Dock = DockStyle.Fill;
        layout.Controls.Add(_numPort, 1, 2);

        AddLabel(layout, "启动参数", 3);
        _txtExtra.Dock = DockStyle.Fill;
        layout.Controls.Add(_txtExtra, 1, 3);

        layout.Controls.Add(_lblStatus, 0, 4);
        layout.SetColumnSpan(_lblStatus, 3);

        _btnStart.Dock = DockStyle.Fill;
        _btnStart.Margin = new Padding(0, 8, 0, 0);
        _btnStart.Click += (_, _) => StartGame();

        root.Controls.Add(layout, 0, 0);
        root.Controls.Add(_btnStart, 0, 1);
        Controls.Add(root);
    }

    private static void AddLabel(TableLayoutPanel layout, string text, int row)
    {
        layout.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, row);
    }

    private void ApplyConfig(LauncherConfig config)
    {
        _txtRoot.Text = string.IsNullOrWhiteSpace(config.ClientRoot)
            ? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)
            : config.ClientRoot;
        _txtHost.Text = config.ServerHost;
        _numPort.Value = Math.Clamp(config.LoginPort, 1, 65535);
        _txtExtra.Text = config.ExtraArguments;
    }

    private LauncherConfig LoadConfig()
    {
        try
        {
            if (File.Exists(_configPath))
            {
                return JsonSerializer.Deserialize<LauncherConfig>(File.ReadAllText(_configPath))
                    ?? new LauncherConfig();
            }
        }
        catch
        {
            // 配置损坏时直接使用默认值。
        }
        return new LauncherConfig();
    }

    private void SaveConfig(LauncherConfig config)
    {
        try
        {
            File.WriteAllText(_configPath, JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true
            }));
        }
        catch
        {
            // 保存失败不影响本次启动。
        }
    }

    private void BrowseRoot()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择热血江湖游戏根目录",
            SelectedPath = _txtRoot.Text
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _txtRoot.Text = dialog.SelectedPath;
        }
    }

    private void StartGame()
    {
        var config = new LauncherConfig
        {
            ClientRoot = _txtRoot.Text.Trim().Trim('"'),
            ServerHost = _txtHost.Text.Trim(),
            LoginPort = (int)_numPort.Value,
            ExtraArguments = _txtExtra.Text.Trim()
        };

        try
        {
            if (string.IsNullOrWhiteSpace(config.ClientRoot))
            {
                throw new InvalidOperationException("请填写客户端目录。");
            }
            if (string.IsNullOrWhiteSpace(config.ServerHost))
            {
                throw new InvalidOperationException("请填写服务器 IP。");
            }

            var root = Path.GetFullPath(config.ClientRoot);
            var directClient = Path.Combine(root, "Client.exe");
            var clientDirectory = File.Exists(directClient) ? root : Path.Combine(root, "client");
            var clientPath = Path.Combine(clientDirectory, "Client.exe");
            if (!File.Exists(clientPath))
            {
                throw new InvalidOperationException($"找不到客户端：{clientPath}");
            }

            var arguments = $"{config.ServerHost} {config.LoginPort}";
            if (!string.IsNullOrWhiteSpace(config.ExtraArguments))
            {
                arguments += " " + config.ExtraArguments;
            }

            var process = Process.Start(new ProcessStartInfo
            {
                FileName = clientPath,
                Arguments = arguments,
                WorkingDirectory = clientDirectory,
                UseShellExecute = false
            }) ?? throw new InvalidOperationException("启动 Client.exe 失败。");

            SaveConfig(config);
            _lblStatus.Text = $"已启动，进程 PID：{process.Id}";
        }
        catch (Exception ex)
        {
            _lblStatus.Text = ex.Message;
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
