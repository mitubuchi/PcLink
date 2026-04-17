using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using PCLink.Core.Display;

namespace PCLink.Host.App
{
    /// <summary>
    /// リモートディスプレイのプレビューフォーム。
    /// DisplayReceiverService.OnFrameReceived を受け取り PictureBox に表示する。
    /// </summary>
    public class RemoteDisplayForm : Form
    {
        // ── Controls ─────────────────────────────────────────────────────────
        private PictureBox   _pictureBox   = null!;
        private StatusStrip  _statusStrip  = null!;
        private ToolStripStatusLabel _lblFps        = null!;
        private ToolStripStatusLabel _lblResolution = null!;
        private ToolStripStatusLabel _lblLatency    = null!;
        private ContextMenuStrip _contextMenu = null!;
        private DisplaySettingsPanel _settingsPanel = null!;

        // ── State ────────────────────────────────────────────────────────────
        private bool   _fullScreen;
        private FormBorderStyle _savedBorderStyle;
        private FormWindowState _savedWindowState;
        private Rectangle       _savedBounds;

        private volatile Bitmap _pendingFrame;
        private int    _frameCount;
        private DateTime _fpsTimestamp = DateTime.UtcNow;
        private float  _currentFps;
        private long   _lastFrameTick;

        // ── Constructor ──────────────────────────────────────────────────────

        public RemoteDisplayForm()
        {
            InitializeComponent();
        }

        // ── Attach to receiver ───────────────────────────────────────────────

        public void AttachReceiver(DisplayReceiverService receiver)
        {
            receiver.OnFrameReceived -= OnFrameReceived;
            receiver.OnFrameReceived += OnFrameReceived;
        }

        // ── Event from receiver (any thread) ─────────────────────────────────

        private void OnFrameReceived(object sender, Bitmap frame)
        {
            // 古いフレームは破棄して最新のみ保持
            var old = Interlocked.Exchange(ref _pendingFrame, frame);
            old?.Dispose();

            _frameCount++;
            _lastFrameTick = DateTime.UtcNow.Ticks;

            BeginInvoke(new Action(ApplyPendingFrame));
        }

        private void ApplyPendingFrame()
        {
            var frame = Interlocked.Exchange(ref _pendingFrame, null);
            if (frame == null) return;

            // 前のフレームを破棄してから差し替え
            var old = _pictureBox.Image;
            _pictureBox.Image = frame;
            old?.Dispose();

            UpdateStatusBar(frame.Width, frame.Height);
        }

        // ── Status bar ───────────────────────────────────────────────────────

        private void UpdateStatusBar(int w, int h)
        {
            var now = DateTime.UtcNow;
            double elapsed = (now - _fpsTimestamp).TotalSeconds;
            if (elapsed >= 1.0)
            {
                _currentFps   = _frameCount / (float)elapsed;
                _frameCount   = 0;
                _fpsTimestamp = now;
            }

            long latencyMs = (DateTime.UtcNow.Ticks - _lastFrameTick) / TimeSpan.TicksPerMillisecond;

            _lblFps.Text        = $"FPS: {_currentFps:F1}";
            _lblResolution.Text = $"{w} × {h}";
            _lblLatency.Text    = $"遅延: {latencyMs} ms";
        }

        // ── InitializeComponent ──────────────────────────────────────────────

        private void InitializeComponent()
        {
            SuspendLayout();
            Text            = "PCLink ─ リモートディスプレイ";
            Size            = new Size(1280, 760);
            MinimumSize     = new Size(640, 480);
            BackColor       = Color.Black;
            StartPosition   = FormStartPosition.CenterScreen;
            Font            = new Font("Yu Gothic UI", 9.5f);

            // PictureBox
            _pictureBox = new PictureBox
            {
                Dock     = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black
            };

            // Status strip
            _statusStrip = new StatusStrip { BackColor = Color.FromArgb(0x1E, 0x3A, 0x5F) };
            _lblFps        = new ToolStripStatusLabel("FPS: --")       { ForeColor = Color.White };
            _lblResolution = new ToolStripStatusLabel("-- × --")       { ForeColor = Color.LightGray, Spring = true };
            _lblLatency    = new ToolStripStatusLabel("遅延: -- ms")   { ForeColor = Color.LightGreen };
            _statusStrip.Items.AddRange(new ToolStripItem[]
                { _lblFps, new ToolStripSeparator(), _lblResolution, new ToolStripSeparator(), _lblLatency });

            // Settings panel (hidden by default, shown as docked right panel)
            _settingsPanel = new DisplaySettingsPanel
            {
                Dock    = DockStyle.Right,
                Width   = 200,
                Visible = false
            };

            // Context menu
            _contextMenu = new ContextMenuStrip();
            _contextMenu.Items.Add("設定パネル切替", null, (_, __) => _settingsPanel.Visible = !_settingsPanel.Visible);
            _contextMenu.Items.Add("フルスクリーン切替", null, (_, __) => ToggleFullScreen());
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add("閉じる", null, (_, __) => Close());

            _pictureBox.ContextMenuStrip = _contextMenu;

            Controls.Add(_pictureBox);
            Controls.Add(_settingsPanel);
            Controls.Add(_statusStrip);

            KeyDown           += OnKeyDown;
            KeyPreview        = true;

            ResumeLayout(false);
            PerformLayout();
        }

        // ── Full-screen toggle ────────────────────────────────────────────────

        private void ToggleFullScreen()
        {
            if (_fullScreen)
            {
                FormBorderStyle = _savedBorderStyle;
                WindowState     = _savedWindowState;
                Bounds          = _savedBounds;
                TopMost         = false;
            }
            else
            {
                _savedBorderStyle = FormBorderStyle;
                _savedWindowState = WindowState;
                _savedBounds      = Bounds;

                FormBorderStyle = FormBorderStyle.None;
                WindowState     = FormWindowState.Maximized;
                TopMost         = true;
            }
            _fullScreen = !_fullScreen;
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11 || (e.KeyCode == Keys.Escape && _fullScreen))
                ToggleFullScreen();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _pictureBox.Image?.Dispose();
            _pendingFrame?.Dispose();
            base.OnFormClosed(e);
        }

        // ── Settings panel interop ────────────────────────────────────────────

        public event EventHandler<DisplaySettings> SettingsChanged
        {
            add    => _settingsPanel.SettingsChanged += value;
            remove => _settingsPanel.SettingsChanged -= value;
        }
    }

    // ── Settings data ─────────────────────────────────────────────────────────

    public class DisplaySettings
    {
        public int Width   { get; set; } = 1920;
        public int Height  { get; set; } = 1080;
        public int Quality { get; set; } = 80;
        public int Fps     { get; set; } = 30;
    }
}
