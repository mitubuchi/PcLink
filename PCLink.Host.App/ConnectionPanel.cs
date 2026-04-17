using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PCLink.Core.Config;
using PCLink.Core.Protocol;

namespace PCLink.Host.App;

public class ConnectionPanel : Panel
{
    // ── Events ────────────────────────────────────────────────────────────
    public event EventHandler<TcpConnection>? Connected;
    public event EventHandler?               Disconnected;

    // ── State ─────────────────────────────────────────────────────────────
    private TcpConnection?           _conn;
    private CancellationTokenSource? _cts;
    private readonly List<string>    _history = new();
    public  string                   DeviceAddress { get; private set; } = "";

    // ── Controls ──────────────────────────────────────────────────────────
    private TextBox       _ipInput    = null!;
    private NumericUpDown _portInput  = null!;
    private TextBox       _pairInput  = null!;
    private Button        _detectBtn  = null!;
    private Button        _connectBtn = null!;
    private Button        _discBtn    = null!;
    private Panel         _indicator  = null!;
    private Label         _stateLabel = null!;
    private ListBox       _histBox    = null!;
    private ListBox       _logBox     = null!;

    static readonly Color AccentBlue  = Color.FromArgb(0x2E, 0x6D, 0xA4);
    static readonly Color AccentRed   = Color.FromArgb(0xC0, 0x39, 0x2B);
    static readonly Color AccentGreen = Color.FromArgb(0x27, 0xAE, 0x60);

    public ConnectionPanel()
    {
        BackColor = Color.White;
        BuildUI();
    }

    // ── UI ────────────────────────────────────────────────────────────────

    private void BuildUI()
    {
        SuspendLayout();

        // ── Title ─────────────────────────────────────────────────────────
        Controls.Add(new Label
        {
            Text      = "  接続",
            Location  = new Point(24, 20),
            Size      = new Size(400, 44),
            Font      = new Font("Yu Gothic UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x33, 0x33, 0x33)
        });

        // ── Connection settings ───────────────────────────────────────────
        var grp = new GroupBox
        {
            Text      = "接続設定",
            Location  = new Point(24, 76),
            Size      = new Size(500, 180),
            Font      = new Font("Yu Gothic UI", 9.5f),
            BackColor = Color.White
        };

        grp.Controls.Add(MkLabel("デバイス IP アドレス:", 28, 150));

        _ipInput = new TextBox { Location = new Point(162, 26), Size = new Size(190, 24), Text = "192.168.137.2" };

        _detectBtn = new Button
        {
            Text      = "自動検出",
            Location  = new Point(360, 24),
            Size      = new Size(90, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = AccentBlue,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 9f),
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
        _detectBtn.Click += OnDetectClick;

        grp.Controls.Add(MkLabel("制御ポート:", 66, 150));
        _portInput = new NumericUpDown
        {
            Location = new Point(162, 62), Size = new Size(90, 24),
            Minimum  = 1024, Maximum = 65535, Value = 7100
        };

        grp.Controls.Add(MkLabel("ペアリングコード:", 106, 150));
        _pairInput = new TextBox
        {
            Location    = new Point(162, 100),
            Size        = new Size(90, 24),
            MaxLength   = 6,
            PlaceholderText = "------"
        };

        grp.Controls.Add(_ipInput);
        grp.Controls.Add(_detectBtn);
        grp.Controls.Add(_portInput);
        grp.Controls.Add(_pairInput);
        Controls.Add(grp);

        // ── Status indicator ──────────────────────────────────────────────
        _indicator = new Panel
        {
            Location  = new Point(24, 272),
            Size      = new Size(32, 32),
            BackColor = Color.LightGray
        };
        _indicator.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillEllipse(new SolidBrush(_indicator.BackColor),
                1, 1, _indicator.Width - 2, _indicator.Height - 2);
        };

        _stateLabel = new Label
        {
            Text      = "未接続",
            Location  = new Point(64, 278),
            Size      = new Size(200, 22),
            Font      = new Font("Yu Gothic UI", 10f),
            ForeColor = Color.Gray
        };

        _connectBtn = MkButton("接続",  new Point(24,  316), new Size(110, 36), AccentGreen);
        _discBtn    = MkButton("切断",  new Point(142, 316), new Size(110, 36), AccentRed);
        _discBtn.Enabled = false;

        _connectBtn.Click += async (_, _) => await ConnectAsync();
        _discBtn.Click    += async (_, _) => await DisconnectAsync();

        Controls.Add(_indicator);
        Controls.Add(_stateLabel);
        Controls.Add(_connectBtn);
        Controls.Add(_discBtn);

        // ── History ───────────────────────────────────────────────────────
        var histGrp = new GroupBox
        {
            Text     = "接続履歴 (最近 5 件)",
            Location = new Point(24, 370),
            Size     = new Size(500, 130),
            Font     = new Font("Yu Gothic UI", 9.5f),
            BackColor = Color.White
        };
        _histBox = new ListBox
        {
            Location    = new Point(8, 22),
            Size        = new Size(484, 100),
            BorderStyle = BorderStyle.None,
            Font        = new Font("Consolas", 9f)
        };
        _histBox.DoubleClick += OnHistoryDoubleClick;
        histGrp.Controls.Add(_histBox);
        Controls.Add(histGrp);

        // ── Log ───────────────────────────────────────────────────────────
        Controls.Add(new Label
        {
            Text     = "ログ",
            Location = new Point(24, 510),
            Size     = new Size(60, 20),
            Font     = new Font("Yu Gothic UI", 9.5f),
            ForeColor = Color.Gray
        });
        _logBox = new ListBox
        {
            Location            = new Point(24, 532),
            Size                = new Size(500, 120),
            Anchor              = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BorderStyle         = BorderStyle.FixedSingle,
            Font                = new Font("Consolas", 8.5f),
            ScrollAlwaysVisible = true
        };
        Resize += (_, _) =>
        {
            if (_logBox == null) return;
            _logBox.Width = Width - 48;
            grp.Width     = Width - 48;
            histGrp.Width = Width - 48;
        };
        Controls.Add(_logBox);

        ResumeLayout(false);
    }

    private static Label MkLabel(string text, int y, int w) =>
        new() { Text = text, Location = new Point(8, y + 4), Size = new Size(w, 22),
            TextAlign = ContentAlignment.MiddleLeft };

    private static Button MkButton(string text, Point loc, Size sz, Color bg) =>
        new()
        {
            Text      = text, Location = loc, Size = sz,
            FlatStyle = FlatStyle.Flat, BackColor = bg,
            ForeColor = Color.White, Cursor = Cursors.Hand,
            Font      = new Font("Yu Gothic UI", 10f),
            FlatAppearance = { BorderSize = 0 }
        };

    // ── Auto-detect ───────────────────────────────────────────────────────

    private void OnDetectClick(object? sender, EventArgs e)
    {
        var found = new List<string>();

        // Try RNDIS/USB interfaces first
        foreach (var nic in NetworkInterfaceDetector.DetectRndisInterfaces())
        {
            if (!string.IsNullOrEmpty(nic.IpAddress))
                found.Add(nic.IpAddress);
        }

        // Fallback: any IPv4 address in 192.168.137.x range
        if (found.Count == 0)
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up))
            {
                foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                {
                    if (ua.Address.AddressFamily == AddressFamily.InterNetwork &&
                        ua.Address.ToString().StartsWith("192.168.137."))
                    {
                        // Assume device is .2 when host is .1
                        var parts    = ua.Address.ToString().Split('.');
                        parts[3]     = parts[3] == "1" ? "2" : "1";
                        found.Add(string.Join(".", parts));
                    }
                }
            }
        }

        if (found.Count > 0)
        {
            _ipInput.Text = found[0];
            AppendLog($"自動検出: {found[0]}");
        }
        else
        {
            MessageBox.Show("RNDIS/USB インターフェースが見つかりませんでした。\nIP アドレスを手動で入力してください。",
                "PCLink", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // ── Connect / Disconnect ──────────────────────────────────────────────

    private async Task ConnectAsync()
    {
        string ip   = _ipInput.Text.Trim();
        int    port = (int)_portInput.Value;

        if (!IPAddress.TryParse(ip, out _))
        {
            MessageBox.Show("有効な IP アドレスを入力してください。", "PCLink",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetState("接続中...", Color.DarkOrange);
        _connectBtn.Enabled = false;
        _cts = new CancellationTokenSource(5000);

        try
        {
            _conn = new TcpConnection();
            await _conn.ConnectAsync(ip, port, _cts.Token);

            DeviceAddress = ip;
            SetState("接続済み", Color.FromArgb(0x27, 0xAE, 0x60));
            _discBtn.Enabled = true;
            AppendLog($"接続: {ip}:{port}");
            AddHistory(ip);

            Connected?.Invoke(this, _conn);
        }
        catch (OperationCanceledException)
        {
            SetState("タイムアウト", Color.DarkRed);
            AppendLog("接続タイムアウト。");
            _conn?.Dispose();
            _conn = null;
            _connectBtn.Enabled = true;
        }
        catch (Exception ex)
        {
            SetState("エラー", Color.DarkRed);
            AppendLog($"エラー: {ex.Message}");
            _conn?.Dispose();
            _conn = null;
            _connectBtn.Enabled = true;
        }
    }

    public async Task DisconnectAsync()
    {
        if (_conn == null) return;
        _cts?.Cancel();
        await _conn.DisconnectAsync();
        _conn.Dispose();
        _conn = null;

        SetState("未接続", Color.LightGray);
        _discBtn.Enabled    = false;
        _connectBtn.Enabled = true;
        DeviceAddress       = "";
        AppendLog("切断しました。");
        Disconnected?.Invoke(this, EventArgs.Empty);
    }

    public void RequestDisconnect() => _ = DisconnectAsync();

    // ── History ───────────────────────────────────────────────────────────

    private void AddHistory(string ip)
    {
        _history.Remove(ip);
        _history.Insert(0, ip);
        if (_history.Count > 5) _history.RemoveAt(5);
        _histBox.Items.Clear();
        foreach (var h in _history) _histBox.Items.Add(h);
    }

    private void OnHistoryDoubleClick(object? sender, EventArgs e)
    {
        if (_histBox.SelectedItem is string ip)
            _ipInput.Text = ip;
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetState(string text, Color indicatorColor)
    {
        if (InvokeRequired) { Invoke(() => SetState(text, indicatorColor)); return; }
        _stateLabel.Text      = text;
        _stateLabel.ForeColor = indicatorColor == Color.LightGray ? Color.Gray : indicatorColor;
        _indicator.BackColor  = indicatorColor;
        _indicator.Invalidate();
    }

    public void AppendLog(string msg)
    {
        if (InvokeRequired) { Invoke(() => AppendLog(msg)); return; }
        _logBox.Items.Add($"[{DateTime.Now:HH:mm:ss}] {msg}");
        _logBox.TopIndex = _logBox.Items.Count - 1;
    }
}
