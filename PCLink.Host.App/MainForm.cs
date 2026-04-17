using System.Diagnostics;
using System.Net;
using PCLink.Core.Display;
using PCLink.Core.Protocol;
using Microsoft.Win32;

namespace PCLink.Host.App;

public class MainForm : Form
{
    // ── Colors ────────────────────────────────────────────────────────────
    static readonly Color SidebarBg     = Color.FromArgb(0x1E, 0x3A, 0x5F);
    static readonly Color SidebarHover  = Color.FromArgb(0x2A, 0x4E, 0x78);
    static readonly Color SidebarActive = Color.FromArgb(0x2E, 0x6D, 0xA4);
    static readonly Color SidebarFg     = Color.FromArgb(0xCC, 0xCC, 0xCC);

    // ── Layout controls ───────────────────────────────────────────────────
    private Panel       _sidebar      = null!;
    private Panel       _contentArea  = null!;
    private StatusStrip _statusStrip  = null!;
    private ToolStripStatusLabel _sbState = null!;
    private ToolStripStatusLabel _sbFps   = null!;
    private ToolStripStatusLabel _sbCpu   = null!;

    // ── Nav buttons ───────────────────────────────────────────────────────
    private Button _navConnect  = null!;
    private Button _navMonitor  = null!;
    private Button _navInput    = null!;
    private Button _navStorage  = null!;
    private Button _navSettings = null!;
    private Button _activeNav   = null!;

    // ── Content panels ────────────────────────────────────────────────────
    private ConnectionPanel _connPanel     = null!;
    private StatusDashboard _dashboard     = null!;
    private Panel           _monitorPanel  = null!;
    private Panel           _inputPanel    = null!;
    private Panel           _storagePanel  = null!;
    private Panel           _settingsPanel = null!;

    // ── Tray ─────────────────────────────────────────────────────────────
    private NotifyIcon       _trayIcon = null!;
    private ContextMenuStrip _trayMenu = null!;

    // ── Services ──────────────────────────────────────────────────────────
    private TcpConnection?           _activeConnection;
    private DisplayReceiverService?  _displayReceiver;
    private CancellationTokenSource? _receiverCts;
    private RemoteDisplayForm?       _displayForm;

    // ── Stats ─────────────────────────────────────────────────────────────
    private System.Windows.Forms.Timer _statsTimer = null!;
    private DateTime  _cpuLastTime  = DateTime.UtcNow;
    private TimeSpan  _cpuLastUsage = Process.GetCurrentProcess().TotalProcessorTime;
    private int       _frameCount;
    private DateTime  _fpsTimestamp = DateTime.UtcNow;

    // ── Constructor ───────────────────────────────────────────────────────
    public MainForm()
    {
        SuspendLayout();
        BuildLayout();
        BuildTray();
        BuildStatsTimer();
        ResumeLayout(false);
        PerformLayout();
    }

    // ── Layout ────────────────────────────────────────────────────────────

    private void BuildLayout()
    {
        Text          = "PCLink ─ ホスト";
        Size          = new Size(1040, 700);
        MinimumSize   = new Size(820, 560);
        BackColor     = Color.White;
        Font          = new Font("Yu Gothic UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;

        BuildStatusStrip();
        BuildSidebar();
        BuildContentArea();
        BuildPanels();
        NavigateTo(_navConnect);
    }

    private void BuildStatusStrip()
    {
        _statusStrip = new StatusStrip { BackColor = Color.FromArgb(0xF0, 0xF0, 0xF0), SizingGrip = false };

        _sbState = new ToolStripStatusLabel("● 未接続") { ForeColor = Color.Gray };
        _sbFps   = new ToolStripStatusLabel("FPS: --")  { ForeColor = Color.Gray, Spring = true, TextAlign = ContentAlignment.MiddleCenter };
        _sbCpu   = new ToolStripStatusLabel("CPU: --")  { ForeColor = Color.Gray };

        _statusStrip.Items.AddRange(new ToolStripItem[]
            { _sbState, new ToolStripSeparator(), _sbFps, new ToolStripSeparator(), _sbCpu });
        Controls.Add(_statusStrip);
    }

    private void BuildSidebar()
    {
        _sidebar = new Panel { Dock = DockStyle.Left, Width = 132, BackColor = SidebarBg };

        var logo = new Label
        {
            Text      = "PCLink",
            Dock      = DockStyle.Top,
            Height    = 58,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 15f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(0x14, 0x28, 0x45)
        };

        _navConnect  = MakeNavBtn("  接続",      0);
        _navMonitor  = MakeNavBtn("  モニター",  1);
        _navInput    = MakeNavBtn("  入力",      2);
        _navStorage  = MakeNavBtn("  ストレージ",3);
        _navSettings = MakeNavBtn("  設定",      4);

        _sidebar.Controls.Add(logo);
        _sidebar.Controls.Add(_navConnect);
        _sidebar.Controls.Add(_navMonitor);
        _sidebar.Controls.Add(_navInput);
        _sidebar.Controls.Add(_navStorage);
        _sidebar.Controls.Add(_navSettings);

        Controls.Add(_sidebar);
    }

    private Button MakeNavBtn(string text, int idx)
    {
        var b = new Button
        {
            Text      = text,
            Location  = new Point(0, 58 + idx * 52),
            Size      = new Size(132, 46),
            FlatStyle = FlatStyle.Flat,
            BackColor = SidebarBg,
            ForeColor = SidebarFg,
            Font      = new Font("Yu Gothic UI", 9.5f),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(14, 0, 0, 0),
            Cursor    = Cursors.Hand,
            FlatAppearance =
            {
                BorderSize         = 0,
                MouseOverBackColor = SidebarHover,
                MouseDownBackColor = SidebarActive
            }
        };
        b.Click += OnNavClick;
        return b;
    }

    private void BuildContentArea()
    {
        _contentArea = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        Controls.Add(_contentArea);
    }

    private void BuildPanels()
    {
        _connPanel = new ConnectionPanel { Dock = DockStyle.Fill };
        _connPanel.Connected    += OnHostConnected;
        _connPanel.Disconnected += OnHostDisconnected;

        _dashboard    = new StatusDashboard { Dock = DockStyle.Fill, Visible = false };
        _monitorPanel = BuildMonitorPanel();
        _inputPanel   = Placeholder("  入力",      "接続後に利用できます。\nキーボード・マウス・ペン・タッチ入力の転送を管理します。");
        _storagePanel = Placeholder("  ストレージ","接続後に利用できます。\niSCSI ストレージ共有の状態を表示します。");
        _settingsPanel = BuildSettingsPanel();

        foreach (var p in new Panel[] { _connPanel, _dashboard, _monitorPanel, _inputPanel, _storagePanel, _settingsPanel })
        {
            p.Visible = false;
            _contentArea.Controls.Add(p);
        }
    }

    private Panel BuildMonitorPanel()
    {
        var p = Placeholder("  モニター", "接続後にリモートディスプレイを表示できます。");

        var btn = new Button
        {
            Text      = "リモートディスプレイを開く",
            Location  = new Point(40, 180),
            Size      = new Size(220, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = SidebarActive,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 10f),
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
        btn.Click += (_, _) => OpenDisplayForm();
        p.Controls.Add(btn);
        return p;
    }

    private Panel BuildSettingsPanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        p.Controls.Add(new Label
        {
            Text      = "  設定",
            Location  = new Point(30, 30),
            Size      = new Size(500, 44),
            Font      = new Font("Yu Gothic UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x33, 0x33, 0x33)
        });

        int y = 100;
        var chkBoot = new CheckBox
        {
            Text     = "Windows 起動時に自動起動",
            Location = new Point(40, y), Size = new Size(280, 26),
            Checked  = IsStartupRegistered("PCLink.Host")
        };
        chkBoot.CheckedChanged += (_, _) =>
            SetStartupRegistry("PCLink.Host", chkBoot.Checked);

        var chkTray = new CheckBox
        {
            Text     = "起動時にタスクトレイに格納",
            Location = new Point(40, y + 34), Size = new Size(280, 26)
        };

        p.Controls.Add(chkBoot);
        p.Controls.Add(chkTray);
        return p;
    }

    private static Panel Placeholder(string title, string body)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        p.Controls.Add(new Label
        {
            Text      = title,
            Location  = new Point(30, 30),
            Size      = new Size(600, 44),
            Font      = new Font("Yu Gothic UI", 18f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x33, 0x33, 0x33)
        });
        p.Controls.Add(new Label
        {
            Text      = body,
            Location  = new Point(40, 90),
            Size      = new Size(600, 60),
            Font      = new Font("Yu Gothic UI", 10f),
            ForeColor = Color.Gray
        });
        return p;
    }

    // ── Navigation ────────────────────────────────────────────────────────

    private void OnNavClick(object? sender, EventArgs e)
    {
        if (sender is Button b) NavigateTo(b);
    }

    private void NavigateTo(Button btn)
    {
        if (_activeNav != null)
        {
            _activeNav.BackColor = SidebarBg;
            _activeNav.ForeColor = SidebarFg;
        }
        btn.BackColor = SidebarActive;
        btn.ForeColor = Color.White;
        _activeNav = btn;

        bool connected = _activeConnection != null;

        _connPanel.Visible     = btn == _navConnect && !connected;
        _dashboard.Visible     = btn == _navConnect && connected;
        _monitorPanel.Visible  = btn == _navMonitor;
        _inputPanel.Visible    = btn == _navInput;
        _storagePanel.Visible  = btn == _navStorage;
        _settingsPanel.Visible = btn == _navSettings;
    }

    // ── Connection events ─────────────────────────────────────────────────

    private void OnHostConnected(object? sender, TcpConnection conn)
    {
        _activeConnection = conn;
        SetStatusBar("● 接続済み", Color.DarkGreen);

        _navMonitor.Enabled = true;
        _navInput.Enabled   = true;
        _navStorage.Enabled = true;

        // Start receiver for display frames
        _receiverCts    = new CancellationTokenSource();
        _displayReceiver = new DisplayReceiverService();
        _displayReceiver.OnFrameReceived += (_, _) =>
        {
            Interlocked.Increment(ref _frameCount);
        };
        _ = RunReceiverAsync(_receiverCts.Token);

        _dashboard.StartMonitoring(_connPanel.DeviceAddress);
        NavigateTo(_navConnect); // refresh to show dashboard
    }

    private void OnHostDisconnected(object? sender, EventArgs e)
    {
        _receiverCts?.Cancel();
        _activeConnection = null;
        _displayReceiver  = null;

        SetStatusBar("● 未接続", Color.Gray);
        _sbFps.Text = "FPS: --";

        _navMonitor.Enabled = false;
        _navInput.Enabled   = false;
        _navStorage.Enabled = false;

        _dashboard.StopMonitoring();
        NavigateTo(_navConnect);
    }

    private async Task RunReceiverAsync(CancellationToken ct)
    {
        try { await _displayReceiver!.StartAsync(_activeConnection!, ct); }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (InvokeRequired) Invoke(() => _connPanel.AppendLog($"受信エラー: {ex.Message}"));
        }
    }

    // ── Display form ──────────────────────────────────────────────────────

    private void OpenDisplayForm()
    {
        if (_displayReceiver == null)
        {
            MessageBox.Show("先に接続してください。", "PCLink", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_displayForm == null || _displayForm.IsDisposed)
        {
            _displayForm = new RemoteDisplayForm();
            _displayForm.AttachReceiver(_displayReceiver);
            _displayForm.FormClosed += (_, _) => _displayForm = null;
        }
        _displayForm.Show();
        _displayForm.BringToFront();
    }

    // ── Tray ─────────────────────────────────────────────────────────────

    private void BuildTray()
    {
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("PCLink を開く",  null, (_, _) => ShowWindow());
        _trayMenu.Items.Add("切断",           null, (_, _) => _connPanel.RequestDisconnect());
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("終了",           null, (_, _) => ForceClose());

        _trayIcon = new NotifyIcon
        {
            Icon             = SystemIcons.Application,
            Text             = "PCLink ─ ホスト",
            Visible          = true,
            ContextMenuStrip = _trayMenu
        };
        _trayIcon.DoubleClick += (_, _) => ShowWindow();
    }

    private void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
    }

    private void ForceClose()
    {
        _trayIcon.Visible = false;
        Application.Exit();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            _trayIcon.ShowBalloonTip(1500, "PCLink", "タスクトレイに格納されました。", ToolTipIcon.Info);
            return;
        }
        _trayIcon.Visible = false;
        base.OnFormClosing(e);
    }

    // ── Stats timer ──────────────────────────────────────────────────────

    private void BuildStatsTimer()
    {
        _statsTimer = new System.Windows.Forms.Timer { Interval = 500 };
        _statsTimer.Tick += OnStatsTick;
        _statsTimer.Start();
    }

    private void OnStatsTick(object? sender, EventArgs e)
    {
        // CPU (process-based)
        var now      = DateTime.UtcNow;
        var proc     = Process.GetCurrentProcess();
        var cpu      = proc.TotalProcessorTime;
        double wallSec = (now - _cpuLastTime).TotalSeconds;
        double cpuSec  = (cpu - _cpuLastUsage).TotalSeconds;
        _cpuLastTime  = now;
        _cpuLastUsage = cpu;
        if (wallSec > 0)
        {
            float pct = (float)(cpuSec / wallSec / Environment.ProcessorCount * 100f);
            _sbCpu.Text      = $"CPU: {pct:F0}%";
            _sbCpu.ForeColor = pct > 80 ? Color.DarkRed : Color.FromArgb(0x44, 0x44, 0x44);
        }

        // FPS
        if (_activeConnection != null)
        {
            double elapsed = (DateTime.UtcNow - _fpsTimestamp).TotalSeconds;
            if (elapsed >= 1.0)
            {
                float fps       = _frameCount / (float)elapsed;
                _frameCount     = 0;
                _fpsTimestamp   = DateTime.UtcNow;
                _sbFps.Text     = $"FPS: {fps:F1}";
                _dashboard.UpdateDisplayStats(fps, 0);
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void SetStatusBar(string text, Color color)
    {
        if (InvokeRequired) { Invoke(() => SetStatusBar(text, color)); return; }
        _sbState.Text      = text;
        _sbState.ForeColor = color;
    }

    private static bool IsStartupRegistered(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.GetValue(name) != null;
    }

    private static void SetStartupRegistry(string name, bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (key == null) return;
        if (enable) key.SetValue(name, Application.ExecutablePath);
        else        key.DeleteValue(name, throwOnMissingValue: false);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _statsTimer.Stop();
        _receiverCts?.Cancel();
        _trayIcon?.Dispose();
        base.OnFormClosed(e);
    }
}
