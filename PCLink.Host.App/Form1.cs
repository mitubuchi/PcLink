using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PCLink.Core.Display;
using PCLink.Core.Protocol;

namespace PCLink.Host.App;

public partial class Form1 : Form
{
    // ── Colors ────────────────────────────────────────────────────────────
    static readonly Color HeaderColor = Color.FromArgb(0x1E, 0x3A, 0x5F);
    static readonly Color AccentColor = Color.FromArgb(0x2E, 0x6D, 0xA4);

    // ── Services ──────────────────────────────────────────────────────────
    private TcpListener?              _listener;
    private TcpConnection?            _connection;
    private DisplayReceiverService?   _receiver;
    private CancellationTokenSource?  _cts;
    private RemoteDisplayForm?        _displayForm;

    // ── Header ────────────────────────────────────────────────────────────
    private Panel _headerPanel  = null!;
    private Label _titleLabel   = null!;

    // ── Status ────────────────────────────────────────────────────────────
    private Panel _statusPanel  = null!;
    private Label _statusDot    = null!;
    private Label _statusLabel  = null!;

    // ── Network group ─────────────────────────────────────────────────────
    private GroupBox      _networkGroup  = null!;
    private ComboBox      _nicCombo      = null!;
    private NumericUpDown _portInput     = null!;
    private Button        _listenButton  = null!;
    private Button        _stopButton    = null!;

    // ── Features group ────────────────────────────────────────────────────
    private GroupBox _featuresGroup  = null!;
    private Button   _displayButton  = null!;
    private Button   _pairingButton  = null!;

    // ── Log ───────────────────────────────────────────────────────────────
    private ListBox _logBox = null!;

    // ── Constructor ───────────────────────────────────────────────────────
    public Form1()
    {
        InitializeComponent();
        BuildLayout();
        PopulateNics();
    }

    // ── Layout ────────────────────────────────────────────────────────────

    private void BuildLayout()
    {
        Text          = "PCLink ─ ホスト";
        Size          = new Size(560, 640);
        MinimumSize   = new Size(440, 520);
        BackColor     = Color.White;
        Font          = new Font("Yu Gothic UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;

        BuildHeader();
        BuildStatusPanel();
        BuildNetworkGroup();
        BuildFeaturesGroup();
        BuildLogArea();
        WireEvents();
    }

    private void BuildHeader()
    {
        _headerPanel = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = HeaderColor };
        _titleLabel  = new Label
        {
            Text      = "  PCLink ─ ホスト",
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
        _statusPanel = new Panel { Location = new Point(12, 62), Size = new Size(520, 32),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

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

    private void BuildNetworkGroup()
    {
        _networkGroup = new GroupBox
        {
            Text      = "ネットワーク設定",
            Location  = new Point(12, 104),
            Size      = new Size(520, 152),
            Anchor    = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Color.White
        };

        var lblNic = MakeLabel("待機インターフェース:", new Point(8, 28));
        _nicCombo = new ComboBox
        {
            Location      = new Point(168, 26),
            Size          = new Size(336, 24),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Anchor        = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        var lblPort = MakeLabel("制御ポート:", new Point(8, 64));
        _portInput = new NumericUpDown
        {
            Location = new Point(168, 62), Size = new Size(100, 24),
            Minimum  = 1024, Maximum = 65535, Value = 7100
        };

        _listenButton = MakeFlatButton("待機開始", new Point(8,   108), new Size(140, 32), AccentColor);
        _stopButton   = MakeFlatButton("停止",     new Point(156, 108), new Size(100, 32), Color.FromArgb(0xC0, 0x39, 0x2B));
        _stopButton.Enabled = false;

        _networkGroup.Controls.AddRange(new Control[] { lblNic, _nicCombo, lblPort, _portInput, _listenButton, _stopButton });
        Controls.Add(_networkGroup);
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

        _displayButton = MakeFlatButton("リモートディスプレイ", new Point(8, 28), new Size(180, 44), AccentColor);
        _displayButton.Enabled = false;

        _pairingButton = MakeFlatButton("ペアリング管理", new Point(196, 28), new Size(140, 44),
            Color.FromArgb(0x6C, 0x75, 0x7D));

        _featuresGroup.Controls.AddRange(new Control[] { _displayButton, _pairingButton });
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

    // ── NIC Population ────────────────────────────────────────────────────

    private void PopulateNics()
    {
        _nicCombo.Items.Clear();
        _nicCombo.Items.Add(new NicItem("すべてのインターフェース (0.0.0.0)", IPAddress.Any));

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up))
        {
            foreach (var ua in nic.GetIPProperties().UnicastAddresses)
            {
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    _nicCombo.Items.Add(new NicItem($"{nic.Name}  ({ua.Address})", ua.Address));
                    break;
                }
            }
        }

        _nicCombo.SelectedIndex = 0;
    }

    // ── Events ────────────────────────────────────────────────────────────

    private void WireEvents()
    {
        _listenButton.Click  += async (_, _) => await StartListeningAsync();
        _stopButton.Click    += async (_, _) => await StopAsync();
        _displayButton.Click += OnDisplayClick;
        _pairingButton.Click += OnPairingClick;

        Resize += (_, _) =>
        {
            if (_logBox != null)
                _logBox.Size = new Size(ClientSize.Width - 24, ClientSize.Height - 400);
        };
    }

    // ── Server Logic ──────────────────────────────────────────────────────

    private async Task StartListeningAsync()
    {
        if (_nicCombo.SelectedItem is not NicItem item) return;

        int port = (int)_portInput.Value;
        _cts     = new CancellationTokenSource();

        _listenButton.Enabled = false;
        _stopButton.Enabled   = true;

        try
        {
            _listener = new TcpListener(item.Address, port);
            _listener.Start();
            SetStatus("接続待機中...", Color.DarkOrange);
            AppendLog($"TCP 待機開始: {item.Address}:{port}");

            var client = await _listener.AcceptTcpClientAsync(_cts.Token);
            var remote = (IPEndPoint?)client.Client.RemoteEndPoint;

            _connection = new TcpConnection(client);
            SetStatus($"接続済み: {remote?.Address}", Color.DarkGreen);
            _displayButton.Enabled = true;
            AppendLog($"デバイスが接続: {remote}");

            _receiver = new DisplayReceiverService();
            _ = RunReceiverAsync(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            AppendLog("待機をキャンセルしました。");
            ResetToIdle();
        }
        catch (Exception ex)
        {
            SetStatus($"エラー: {ex.Message}", Color.DarkRed);
            AppendLog($"エラー: {ex.Message}");
            ResetToIdle();
        }
    }

    private async Task RunReceiverAsync(CancellationToken ct)
    {
        try
        {
            await _receiver!.StartAsync(_connection!, ct);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            AppendLog($"受信エラー: {ex.Message}");
        }
    }

    private async Task StopAsync()
    {
        _cts?.Cancel();
        _listener?.Stop();

        if (_connection != null)
        {
            await _connection.DisconnectAsync();
            _connection.Dispose();
            _connection = null;
        }

        AppendLog("切断しました。");
        SetStatus("未接続", Color.Gray);
        ResetToIdle();
    }

    private void ResetToIdle()
    {
        if (InvokeRequired) { Invoke(ResetToIdle); return; }
        _listenButton.Enabled  = true;
        _stopButton.Enabled    = false;
        _displayButton.Enabled = false;
    }

    // ── Feature Handlers ─────────────────────────────────────────────────

    private void OnDisplayClick(object? sender, EventArgs e)
    {
        if (_displayForm == null || _displayForm.IsDisposed)
        {
            _displayForm = new RemoteDisplayForm();
            if (_receiver != null)
                _displayForm.AttachReceiver(_receiver);
            _displayForm.FormClosed += (_, _) => _displayForm = null;
        }
        _displayForm.Show();
        _displayForm.BringToFront();
    }

    private void OnPairingClick(object? sender, EventArgs e)
    {
        MessageBox.Show("ペアリング管理機能は今後実装予定です。",
            "PCLink", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        _cts?.Cancel();
        _listener?.Stop();
        _connection?.Dispose();
        base.OnFormClosed(e);
    }

    // ── NIC helper ────────────────────────────────────────────────────────

    private sealed class NicItem(string label, IPAddress address)
    {
        public IPAddress Address { get; } = address;
        public override string ToString() => label;
    }
}
