using System.Net;
using PCLink.Core.Display;
using PCLink.Core.Protocol;
using PCLink.Core.Storage;

namespace PCLink.Device.App;

public partial class Form1 : Form
{
    // ── Colors ────────────────────────────────────────────────────────────
    static readonly Color HeaderColor = Color.FromArgb(0x1E, 0x3A, 0x5F);
    static readonly Color AccentColor = Color.FromArgb(0x2E, 0x6D, 0xA4);

    // ── Services ──────────────────────────────────────────────────────────
    private TcpConnection?            _connection;
    private DisplayTransferService?   _displayTransfer;
    private CancellationTokenSource?  _connectCts;
    private CancellationTokenSource?  _displayCts;
    private bool                      _transferring;

    // ── Header ────────────────────────────────────────────────────────────
    private Panel _headerPanel = null!;
    private Label _titleLabel  = null!;

    // ── Status ────────────────────────────────────────────────────────────
    private Panel _statusPanel = null!;
    private Label _statusDot   = null!;
    private Label _statusLabel = null!;

    // ── Connection group ──────────────────────────────────────────────────
    private GroupBox    _connectGroup     = null!;
    private TextBox     _hostIpInput      = null!;
    private NumericUpDown _portInput      = null!;
    private Button      _connectButton    = null!;
    private Button      _disconnectButton = null!;

    // ── Features group ────────────────────────────────────────────────────
    private GroupBox _featuresGroup     = null!;
    private Button   _displayButton     = null!;
    private Button   _storageButton     = null!;

    // ── Log ───────────────────────────────────────────────────────────────
    private ListBox _logBox = null!;

    // ── Constructor ───────────────────────────────────────────────────────
    public Form1()
    {
        InitializeComponent();
        BuildLayout();
    }

    // ── Layout ────────────────────────────────────────────────────────────

    private void BuildLayout()
    {
        Text          = "PCLink ─ デバイス";
        Size          = new Size(560, 640);
        MinimumSize   = new Size(440, 520);
        BackColor     = Color.White;
        Font          = new Font("Yu Gothic UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;

        BuildHeader();
        BuildStatusPanel();
        BuildConnectionGroup();
        BuildFeaturesGroup();
        BuildLogArea();
        WireEvents();
    }

    private void BuildHeader()
    {
        _headerPanel = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = HeaderColor };
        _titleLabel  = new Label
        {
            Text      = "  PCLink ─ デバイス",
            Dock      = DockStyle.Fill,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 14f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(8, 0, 0, 0)
        };
        _headerPanel.Controls.Add(_titleLabel);
        Controls.Add(_headerPanel);
    }

    private void BuildStatusPanel()
    {
        _statusPanel = new Panel
        {
            Location = new Point(12, 62), Size = new Size(520, 32),
            Anchor   = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        _statusDot = new Label
        {
            Text = "●", Location = new Point(0, 5), Size = new Size(22, 22),
            ForeColor = Color.Gray, Font = new Font("Yu Gothic UI", 11f)
        };
        _statusLabel = new Label
        {
            Text = "未接続", Location = new Point(24, 7), Size = new Size(490, 20), ForeColor = Color.Gray
        };
        _statusPanel.Controls.Add(_statusDot);
        _statusPanel.Controls.Add(_statusLabel);
        Controls.Add(_statusPanel);
    }

    private void BuildConnectionGroup()
    {
        _connectGroup = new GroupBox
        {
            Text      = "接続設定",
            Location  = new Point(12, 104),
            Size      = new Size(520, 152),
            Anchor    = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Color.White
        };

        var lblIp = MakeLabel("ホスト IP アドレス:", new Point(8, 28));
        _hostIpInput = new TextBox
        {
            Location = new Point(168, 26), Size = new Size(200, 24),
            Text     = "192.168.137.1"
        };

        var lblPort = MakeLabel("制御ポート:", new Point(8, 64));
        _portInput = new NumericUpDown
        {
            Location = new Point(168, 62), Size = new Size(100, 24),
            Minimum  = 1024, Maximum = 65535, Value = 7100
        };

        _connectButton    = MakeFlatButton("接続",   new Point(8,   108), new Size(120, 32), AccentColor);
        _disconnectButton = MakeFlatButton("切断",   new Point(136, 108), new Size(100, 32), Color.FromArgb(0xC0, 0x39, 0x2B));
        _disconnectButton.Enabled = false;

        _connectGroup.Controls.AddRange(new Control[] { lblIp, _hostIpInput, lblPort, _portInput, _connectButton, _disconnectButton });
        Controls.Add(_connectGroup);
    }

    private void BuildFeaturesGroup()
    {
        _featuresGroup = new GroupBox
        {
            Text      = "機能",
            Location  = new Point(12, 268),
            Size      = new Size(520, 88),
            Anchor    = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Color.White
        };

        _displayButton = MakeFlatButton("ディスプレイ転送 開始", new Point(8, 28), new Size(200, 44), AccentColor);
        _displayButton.Enabled = false;

        _storageButton = MakeFlatButton("ストレージ共有", new Point(216, 28), new Size(140, 44),
            Color.FromArgb(0x6C, 0x75, 0x7D));

        _featuresGroup.Controls.AddRange(new Control[] { _displayButton, _storageButton });
        Controls.Add(_featuresGroup);
    }

    private void BuildLogArea()
    {
        var lblLog = new Label { Text = "ログ", Location = new Point(12, 368), Size = new Size(60, 20) };
        _logBox = new ListBox
        {
            Location            = new Point(12, 390),
            Size                = new Size(520, 200),
            Anchor              = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BorderStyle         = BorderStyle.FixedSingle,
            Font                = new Font("Consolas", 8.5f),
            ScrollAlwaysVisible = true
        };
        Controls.Add(lblLog);
        Controls.Add(_logBox);
    }

    private static Label MakeLabel(string text, Point loc) =>
        new() { Text = text, Location = loc, Size = new Size(158, 22), TextAlign = ContentAlignment.MiddleLeft };

    private static Button MakeFlatButton(string text, Point loc, Size sz, Color bg) =>
        new()
        {
            Text      = text, Location = loc, Size = sz,
            FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 9.5f), Cursor = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };

    // ── Events ────────────────────────────────────────────────────────────

    private void WireEvents()
    {
        _connectButton.Click    += async (_, _) => await ConnectAsync();
        _disconnectButton.Click += async (_, _) => await DisconnectAsync();
        _displayButton.Click    += async (_, _) => await ToggleDisplayTransferAsync();
        _storageButton.Click    += OnStorageClick;

        Resize += (_, _) =>
        {
            if (_logBox != null)
                _logBox.Size = new Size(ClientSize.Width - 24, ClientSize.Height - 400);
        };
    }

    // ── Connection Logic ──────────────────────────────────────────────────

    private async Task ConnectAsync()
    {
        string host = _hostIpInput.Text.Trim();
        if (string.IsNullOrEmpty(host))
        {
            MessageBox.Show("ホスト IP アドレスを入力してください。", "PCLink",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!IPAddress.TryParse(host, out _))
        {
            MessageBox.Show("有効な IP アドレスを入力してください。", "PCLink",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int port = (int)_portInput.Value;
        _connectCts = new CancellationTokenSource(5000);

        _connectButton.Enabled    = false;
        _disconnectButton.Enabled = false;
        SetStatus("接続中...", Color.DarkOrange);
        AppendLog($"ホストへ接続中: {host}:{port}");

        try
        {
            _connection = new TcpConnection();
            await _connection.ConnectAsync(host, port, _connectCts.Token);

            SetStatus($"接続済み: {host}", Color.DarkGreen);
            AppendLog("接続しました。");

            _disconnectButton.Enabled = true;
            _displayButton.Enabled    = true;
        }
        catch (OperationCanceledException)
        {
            AppendLog("接続タイムアウト。");
            SetStatus("タイムアウト", Color.DarkRed);
            _connection?.Dispose();
            _connection = null;
            _connectButton.Enabled = true;
        }
        catch (Exception ex)
        {
            AppendLog($"接続エラー: {ex.Message}");
            SetStatus($"エラー: {ex.Message}", Color.DarkRed);
            _connection?.Dispose();
            _connection = null;
            _connectButton.Enabled = true;
        }
    }

    private async Task DisconnectAsync()
    {
        await StopDisplayTransferAsync();

        if (_connection != null)
        {
            await _connection.DisconnectAsync();
            _connection.Dispose();
            _connection = null;
        }

        SetStatus("未接続", Color.Gray);
        AppendLog("切断しました。");

        _connectButton.Enabled    = true;
        _disconnectButton.Enabled = false;
        _displayButton.Enabled    = false;
    }

    // ── Display Transfer ─────────────────────────────────────────────────

    private async Task ToggleDisplayTransferAsync()
    {
        if (_transferring)
            await StopDisplayTransferAsync();
        else
            await StartDisplayTransferAsync();
    }

    private async Task StartDisplayTransferAsync()
    {
        if (_connection == null) return;

        _displayCts     = new CancellationTokenSource();
        _displayTransfer = new DisplayTransferService();
        _transferring    = true;

        _displayButton.Text      = "ディスプレイ転送 停止";
        _displayButton.BackColor = Color.FromArgb(0xC0, 0x39, 0x2B);
        AppendLog("ディスプレイ転送を開始しました。");

        _ = RunDisplayTransferAsync(_displayCts.Token);
        await Task.CompletedTask;
    }

    private async Task RunDisplayTransferAsync(CancellationToken ct)
    {
        try
        {
            await _displayTransfer!.StartAsync(_connection!, targetFps: 30, ct);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            AppendLog($"転送エラー: {ex.Message}");
        }
        finally
        {
            SetTransferStopped();
        }
    }

    private async Task StopDisplayTransferAsync()
    {
        if (!_transferring) return;

        _displayCts?.Cancel();

        if (_displayTransfer != null)
        {
            await _displayTransfer.StopAsync();
            _displayTransfer.Dispose();
            _displayTransfer = null;
        }

        SetTransferStopped();
        AppendLog("ディスプレイ転送を停止しました。");
    }

    private void SetTransferStopped()
    {
        if (InvokeRequired) { Invoke(SetTransferStopped); return; }
        _transferring            = false;
        _displayButton.Text      = "ディスプレイ転送 開始";
        _displayButton.BackColor = AccentColor;
    }

    // ── Storage ───────────────────────────────────────────────────────────

    private void OnStorageClick(object? sender, EventArgs e)
    {
        var form = new StorageShareForm();
        form.Show(this);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetStatus(string text, Color color)
    {
        if (InvokeRequired) { Invoke(() => SetStatus(text, color)); return; }
        _statusDot.ForeColor   = color;
        _statusLabel.Text      = text;
        _statusLabel.ForeColor = color;
    }

    private void AppendLog(string message)
    {
        if (InvokeRequired) { Invoke(() => AppendLog(message)); return; }
        _logBox.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        _logBox.TopIndex = _logBox.Items.Count - 1;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _connectCts?.Cancel();
        _displayCts?.Cancel();
        _displayTransfer?.Dispose();
        _connection?.Dispose();
        base.OnFormClosed(e);
    }
}
