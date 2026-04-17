using PCLink.Core.Config;
using PCLink.Core.Input;
using PCLink.Core.Protocol;
using Microsoft.Win32;

namespace PCLink.Device.App;

public class MainForm : Form
{
    // ── Colors ────────────────────────────────────────────────────────────
    static readonly Color HeaderColor  = Color.FromArgb(0x1E, 0x3A, 0x5F);
    static readonly Color AccentColor  = Color.FromArgb(0x2E, 0x6D, 0xA4);
    static readonly Color GreenColor   = Color.FromArgb(0x27, 0xAE, 0x60);

    // ── Services ──────────────────────────────────────────────────────────
    private readonly DeviceService          _service = new();
    private          CancellationTokenSource? _cts;

    // ── Controls ──────────────────────────────────────────────────────────
    private Panel  _headerPanel    = null!;
    private Panel  _statusArea     = null!;
    private Label  _statusIcon     = null!;
    private Label  _statusTitle    = null!;
    private Label  _statusSubtitle = null!;
    private Label  _lblPort        = null!;

    private CheckBox _chkDisplay   = null!;
    private CheckBox _chkKeyboard  = null!;
    private CheckBox _chkPen       = null!;
    private CheckBox _chkTouch     = null!;
    private CheckBox _chkStorage   = null!;

    private Button _btnStartStop   = null!;
    private Button _btnStorage     = null!;

    private ListBox _logBox        = null!;

    // ── Tray ─────────────────────────────────────────────────────────────
    private NotifyIcon       _trayIcon = null!;
    private ContextMenuStrip _trayMenu = null!;

    // ── Connection state ──────────────────────────────────────────────────
    private bool _listening;

    // ── Constructor ───────────────────────────────────────────────────────
    public MainForm()
    {
        SuspendLayout();
        BuildLayout();
        WireServiceEvents();
        BuildTray();
        ResumeLayout(false);
        PerformLayout();
    }

    // ── Layout ────────────────────────────────────────────────────────────

    private void BuildLayout()
    {
        Text          = "PCLink ─ デバイス";
        Size          = new Size(400, 620);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox   = false;
        BackColor     = Color.White;
        Font          = new Font("Yu Gothic UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;

        BuildHeader();
        BuildStatusArea();
        BuildToggles();
        BuildButtons();
        BuildLog();
    }

    private void BuildHeader()
    {
        _headerPanel = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = HeaderColor };
        _headerPanel.Controls.Add(new Label
        {
            Text      = "  PCLink ─ デバイス",
            Dock      = DockStyle.Fill,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 14f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(8, 0, 0, 0)
        });
        Controls.Add(_headerPanel);
    }

    private void BuildStatusArea()
    {
        _statusArea = new Panel
        {
            Location  = new Point(0, 52),
            Size      = new Size(400, 150),
            BackColor = Color.FromArgb(0xF5, 0xF8, 0xFF)
        };

        _statusIcon = new Label
        {
            Text      = "○",
            Location  = new Point(0, 20),
            Size      = new Size(400, 56),
            Font      = new Font("Yu Gothic UI", 36f),
            ForeColor = Color.LightGray,
            TextAlign = ContentAlignment.MiddleCenter
        };

        _statusTitle = new Label
        {
            Text      = "接続待機中...",
            Location  = new Point(0, 84),
            Size      = new Size(400, 32),
            Font      = new Font("Yu Gothic UI", 14f, FontStyle.Bold),
            ForeColor = Color.Gray,
            TextAlign = ContentAlignment.MiddleCenter
        };

        _statusSubtitle = new Label
        {
            Text      = "「開始」を押して Host からの接続を待ちます",
            Location  = new Point(0, 118),
            Size      = new Size(400, 24),
            Font      = new Font("Yu Gothic UI", 8.5f),
            ForeColor = Color.Gray,
            TextAlign = ContentAlignment.MiddleCenter
        };

        _statusArea.Controls.Add(_statusIcon);
        _statusArea.Controls.Add(_statusTitle);
        _statusArea.Controls.Add(_statusSubtitle);
        Controls.Add(_statusArea);
    }

    private void BuildToggles()
    {
        int y = 218;
        Controls.Add(new Label
        {
            Text      = "共有する機能",
            Location  = new Point(20, y),
            Size      = new Size(340, 24),
            Font      = new Font("Yu Gothic UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x33, 0x55, 0x88)
        });

        y += 30;
        _chkDisplay  = MkCheck("画面共有 (モニター)",    y);      y += 30;
        _chkKeyboard = MkCheck("キーボード / マウス共有", y);      y += 30;
        _chkPen      = MkCheck("ペン入力共有",            y);      y += 30;
        _chkTouch    = MkCheck("タッチ入力共有",          y);      y += 30;
        _chkStorage  = MkCheck("ストレージ共有",          y);

        _chkDisplay.Checked  = true;
        _chkKeyboard.Checked = true;

        _lblPort = new Label
        {
            Text      = "待機ポート: 7100",
            Location  = new Point(20, y + 34),
            Size      = new Size(340, 22),
            Font      = new Font("Yu Gothic UI", 9f),
            ForeColor = Color.Gray
        };
        Controls.Add(_lblPort);
    }

    private CheckBox MkCheck(string text, int y)
    {
        var cb = new CheckBox
        {
            Text     = text,
            Location = new Point(24, y),
            Size     = new Size(340, 26),
            Font     = new Font("Yu Gothic UI", 9.5f)
        };
        cb.CheckedChanged += SyncFeatureFlags;
        Controls.Add(cb);
        return cb;
    }

    private void BuildButtons()
    {
        int y = 398;

        _btnStartStop = new Button
        {
            Text      = "開始",
            Location  = new Point(20, y),
            Size      = new Size(168, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = GreenColor,
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 11f, FontStyle.Bold),
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
        _btnStartStop.Click += async (_, _) => await ToggleServiceAsync();

        _btnStorage = new Button
        {
            Text      = "ストレージ設定...",
            Location  = new Point(196, y),
            Size      = new Size(168, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0x6C, 0x75, 0x7D),
            ForeColor = Color.White,
            Font      = new Font("Yu Gothic UI", 10f),
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
        _btnStorage.Click += (_, _) => new StorageShareForm().Show(this);

        // Settings: startup + minimize to tray
        int sy = 446;
        var chkBoot = new CheckBox
        {
            Text     = "Windows 起動時に自動起動",
            Location = new Point(20, sy), Size = new Size(340, 24),
            Font     = new Font("Yu Gothic UI", 9f),
            Checked  = IsStartupRegistered("PCLink.Device")
        };
        chkBoot.CheckedChanged += (_, _) =>
            SetStartupRegistry("PCLink.Device", chkBoot.Checked);

        Controls.Add(_btnStartStop);
        Controls.Add(_btnStorage);
        Controls.Add(chkBoot);
    }

    private void BuildLog()
    {
        Controls.Add(new Label
        {
            Text      = "ログ",
            Location  = new Point(20, 476),
            Size      = new Size(60, 20),
            ForeColor = Color.Gray
        });
        _logBox = new ListBox
        {
            Location            = new Point(20, 498),
            Size                = new Size(344, 82),
            BorderStyle         = BorderStyle.FixedSingle,
            Font                = new Font("Consolas", 8f),
            ScrollAlwaysVisible = true
        };
        Controls.Add(_logBox);
    }

    // ── Service events ────────────────────────────────────────────────────

    private void WireServiceEvents()
    {
        _service.StateChanged    += OnServiceStateChanged;
        _service.HostConnected   += OnHostConnected;
        _service.HostDisconnected += OnHostDisconnected;
        _service.LogMessage      += (_, msg) => AppendLog(msg);
    }

    private void OnServiceStateChanged(object? sender, ConnectionState state)
    {
        if (InvokeRequired) { Invoke(() => OnServiceStateChanged(sender, state)); return; }

        switch (state)
        {
            case ConnectionState.Connecting:
                _statusIcon.Text      = "◎";
                _statusIcon.ForeColor = Color.DarkOrange;
                _statusTitle.Text     = "接続待機中...";
                _statusTitle.ForeColor = Color.DarkOrange;
                _statusSubtitle.Text  = "Host からの接続を待っています";
                break;
            case ConnectionState.Connected:
                break;
            case ConnectionState.Disconnected:
                _statusIcon.Text      = "○";
                _statusIcon.ForeColor = Color.LightGray;
                _statusTitle.Text     = "停止中";
                _statusTitle.ForeColor = Color.Gray;
                _statusSubtitle.Text  = "「開始」を押して待機を開始します";
                _btnStartStop.Text      = "開始";
                _btnStartStop.BackColor = GreenColor;
                _listening = false;
                break;
        }
    }

    private void OnHostConnected(object? sender, string remoteAddress)
    {
        if (InvokeRequired) { Invoke(() => OnHostConnected(sender, remoteAddress)); return; }
        _statusIcon.Text       = "●";
        _statusIcon.ForeColor  = GreenColor;
        _statusTitle.Text      = "接続済み";
        _statusTitle.ForeColor = GreenColor;
        _statusSubtitle.Text   = $"Host: {remoteAddress}";
        _trayIcon.ShowBalloonTip(2000, "PCLink", $"Host が接続しました ({remoteAddress})", ToolTipIcon.Info);
    }

    private void OnHostDisconnected(object? sender, EventArgs e)
    {
        if (InvokeRequired) { Invoke(() => OnHostDisconnected(sender, e)); return; }
        // State change to Connecting is handled by StateChanged event
    }

    // ── Start / Stop ──────────────────────────────────────────────────────

    private async Task ToggleServiceAsync()
    {
        if (_listening)
        {
            await _service.StopAsync();
            _cts?.Cancel();
            _listening              = false;
            _btnStartStop.Text      = "開始";
            _btnStartStop.BackColor = GreenColor;
        }
        else
        {
            SyncFeatureFlags(null, EventArgs.Empty);
            _cts = new CancellationTokenSource();
            var profile = ConnectionProfile.CreateDefault();
            _listening              = true;
            _btnStartStop.Text      = "停止";
            _btnStartStop.BackColor = Color.FromArgb(0xC0, 0x39, 0x2B);

            _ = _service.StartListeningAsync(profile, Handle, _cts.Token)
                    .ContinueWith(t =>
                    {
                        if (t.IsFaulted)
                            AppendLog($"サービスエラー: {t.Exception?.GetBaseException().Message}");
                    }, TaskScheduler.FromCurrentSynchronizationContext());
        }
    }

    private void SyncFeatureFlags(object? sender, EventArgs e)
    {
        _service.EnableDisplay  = _chkDisplay.Checked;
        _service.EnableKeyboard = _chkKeyboard.Checked;
        _service.EnablePen      = _chkPen.Checked;
        _service.EnableTouch    = _chkTouch.Checked;
        _service.EnableStorage  = _chkStorage.Checked;
    }

    // ── WndProc ───────────────────────────────────────────────────────────

    protected override void WndProc(ref Message m)
    {
        _service.ProcessWindowMessage(new WindowMessage
        {
            HWnd   = m.HWnd,
            Msg    = m.Msg,
            WParam = m.WParam,
            LParam = m.LParam
        });
        base.WndProc(ref m);
    }

    // ── Tray ─────────────────────────────────────────────────────────────

    private void BuildTray()
    {
        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("PCLink Device を開く", null, (_, _) => ShowWindow());
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("終了", null, (_, _) => ForceClose());

        _trayIcon = new NotifyIcon
        {
            Icon             = SystemIcons.Application,
            Text             = "PCLink ─ デバイス",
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

    // ── Helpers ───────────────────────────────────────────────────────────

    private void AppendLog(string msg)
    {
        if (InvokeRequired) { Invoke(() => AppendLog(msg)); return; }
        _logBox.Items.Add($"[{DateTime.Now:HH:mm:ss}] {msg}");
        _logBox.TopIndex = _logBox.Items.Count - 1;
    }

    private static bool IsStartupRegistered(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run");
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
        _ = _service.StopAsync();
        _service.Dispose();
        _trayIcon?.Dispose();
        base.OnFormClosed(e);
    }
}
