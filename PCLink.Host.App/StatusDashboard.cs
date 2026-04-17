namespace PCLink.Host.App;

public class StatusDashboard : Panel
{
    // ── Public stats ──────────────────────────────────────────────────────
    public float CurrentFps      { get; private set; }
    public long  CurrentLatencyMs { get; private set; }

    // ── State ─────────────────────────────────────────────────────────────
    private DateTime _connectedAt;
    private long     _hidPacketsPerSec;
    private long     _storageReadBps;
    private long     _storageWriteBps;

    // ── Controls ──────────────────────────────────────────────────────────
    private Label _lblDevice      = null!;
    private Label _lblElapsed     = null!;
    private Label _lblFps         = null!;
    private Label _lblLatency     = null!;
    private Label _lblBandwidth   = null!;
    private Label _lblHidPps      = null!;
    private Label _lblStorageRead = null!;
    private Label _lblStorageWrite = null!;

    private System.Windows.Forms.Timer _refreshTimer = null!;

    static readonly Color HeaderColor  = Color.FromArgb(0x1E, 0x3A, 0x5F);
    static readonly Color GoodColor    = Color.FromArgb(0x27, 0xAE, 0x60);
    static readonly Color SectionColor = Color.FromArgb(0xF5, 0xF8, 0xFF);

    public StatusDashboard()
    {
        BackColor = Color.White;
        BuildUI();
    }

    // ── UI ────────────────────────────────────────────────────────────────

    private void BuildUI()
    {
        SuspendLayout();

        // Header
        var header = new Panel
        {
            Location  = new Point(0, 0),
            Dock      = DockStyle.Top,
            Height    = 72,
            BackColor = HeaderColor
        };
        _lblDevice = new Label
        {
            Text      = "接続済み",
            Location  = new Point(20, 10),
            Size      = new Size(600, 28),
            Font      = new Font("Yu Gothic UI", 14f, FontStyle.Bold),
            ForeColor = Color.White
        };
        _lblElapsed = new Label
        {
            Text      = "経過時間: 00:00:00",
            Location  = new Point(20, 42),
            Size      = new Size(400, 22),
            Font      = new Font("Yu Gothic UI", 9.5f),
            ForeColor = Color.FromArgb(0xBB, 0xCC, 0xDD)
        };
        header.Controls.Add(_lblDevice);
        header.Controls.Add(_lblElapsed);
        Controls.Add(header);

        // Sections
        int y = 90;

        y = AddSection("  モニター転送", y, out var monPanel);
        _lblFps       = AddStat(monPanel, "FPS",    "--",  0);
        _lblLatency   = AddStat(monPanel, "遅延",   "-- ms", 1);
        _lblBandwidth = AddStat(monPanel, "帯域",   "-- Mbps", 2);

        y = AddSection("  HID 入力", y, out var hidPanel);
        _lblHidPps = AddStat(hidPanel, "パケット/秒", "--", 0);

        y = AddSection("  ストレージ", y, out var storPanel);
        _lblStorageRead  = AddStat(storPanel, "読み取り", "-- MB/s", 0);
        _lblStorageWrite = AddStat(storPanel, "書き込み", "-- MB/s", 1);

        // Timer
        _refreshTimer = new System.Windows.Forms.Timer { Interval = 500 };
        _refreshTimer.Tick += OnRefreshTick;

        ResumeLayout(false);
    }

    private int AddSection(string title, int y, out Panel content)
    {
        const int SectionHeight = 36;
        const int RowHeight     = 32;
        const int Rows          = 3;

        var titleLbl = new Label
        {
            Text      = title,
            Location  = new Point(24, y),
            Size      = new Size(400, SectionHeight),
            Font      = new Font("Yu Gothic UI", 11f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x33, 0x55, 0x88),
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(titleLbl);

        content = new Panel
        {
            Location  = new Point(24, y + SectionHeight),
            Size      = new Size(680, RowHeight * Rows + 8),
            BackColor = SectionColor,
            Anchor    = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        Controls.Add(content);

        return y + SectionHeight + content.Height + 16;
    }

    private static Label AddStat(Panel parent, string labelText, string initial, int row)
    {
        const int RowH = 32;
        parent.Controls.Add(new Label
        {
            Text      = labelText,
            Location  = new Point(16, row * RowH + 8),
            Size      = new Size(140, 22),
            Font      = new Font("Yu Gothic UI", 9.5f),
            ForeColor = Color.FromArgb(0x55, 0x55, 0x55),
            TextAlign = ContentAlignment.MiddleLeft
        });
        var val = new Label
        {
            Text      = initial,
            Location  = new Point(164, row * RowH + 8),
            Size      = new Size(200, 22),
            Font      = new Font("Consolas", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0x22, 0x44, 0x66),
            TextAlign = ContentAlignment.MiddleLeft
        };
        parent.Controls.Add(val);
        return val;
    }

    // ── Public API ────────────────────────────────────────────────────────

    public void StartMonitoring(string deviceAddress)
    {
        _connectedAt = DateTime.UtcNow;
        _lblDevice.Text = $"接続済み ─ {deviceAddress}";
        ResetStats();
        _refreshTimer.Start();
    }

    public void StopMonitoring()
    {
        _refreshTimer.Stop();
        ResetStats();
        _lblDevice.Text  = "接続済み";
        _lblElapsed.Text = "経過時間: 00:00:00";
    }

    public void UpdateDisplayStats(float fps, long latencyMs)
    {
        CurrentFps       = fps;
        CurrentLatencyMs = latencyMs;
    }

    public void UpdateHidStats(long packetsPerSec)
    {
        _hidPacketsPerSec = packetsPerSec;
    }

    public void UpdateStorageStats(long readBps, long writeBps)
    {
        _storageReadBps  = readBps;
        _storageWriteBps = writeBps;
    }

    // ── Refresh ───────────────────────────────────────────────────────────

    private void OnRefreshTick(object? sender, EventArgs e)
    {
        var elapsed = DateTime.UtcNow - _connectedAt;
        _lblElapsed.Text = $"経過時間: {elapsed:hh\\:mm\\:ss}";

        _lblFps.Text      = CurrentFps > 0 ? $"{CurrentFps:F1}" : "--";
        _lblFps.ForeColor = CurrentFps >= 25 ? GoodColor : Color.DarkOrange;

        _lblLatency.Text  = CurrentLatencyMs > 0 ? $"{CurrentLatencyMs} ms" : "-- ms";

        long bps          = CurrentFps > 0 ? (long)(CurrentFps * 65536 * 8) : 0;
        _lblBandwidth.Text = bps > 0 ? $"{bps / 1_000_000.0:F1} Mbps" : "-- Mbps";

        _lblHidPps.Text = _hidPacketsPerSec > 0 ? $"{_hidPacketsPerSec}" : "--";

        _lblStorageRead.Text  = _storageReadBps  > 0 ? $"{_storageReadBps  / 1_048_576.0:F1} MB/s" : "-- MB/s";
        _lblStorageWrite.Text = _storageWriteBps > 0 ? $"{_storageWriteBps / 1_048_576.0:F1} MB/s" : "-- MB/s";
    }

    private void ResetStats()
    {
        CurrentFps        = 0;
        CurrentLatencyMs  = 0;
        _hidPacketsPerSec = 0;
        _storageReadBps   = 0;
        _storageWriteBps  = 0;

        _lblFps.Text          = "--";
        _lblLatency.Text      = "-- ms";
        _lblBandwidth.Text    = "-- Mbps";
        _lblHidPps.Text       = "--";
        _lblStorageRead.Text  = "-- MB/s";
        _lblStorageWrite.Text = "-- MB/s";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _refreshTimer?.Dispose();
        base.Dispose(disposing);
    }
}
