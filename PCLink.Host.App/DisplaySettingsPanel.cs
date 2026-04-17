using System;
using System.Drawing;
using System.Windows.Forms;

namespace PCLink.Host.App
{
    /// <summary>
    /// 解像度・品質・FPS を設定するサイドパネル。
    /// </summary>
    public class DisplaySettingsPanel : Panel
    {
        public event EventHandler<DisplaySettings> SettingsChanged;

        private ComboBox _resolutionCombo = null!;
        private TrackBar _qualitySlider   = null!;
        private ComboBox _fpsCombo        = null!;
        private Label    _qualityLabel    = null!;
        private Button   _applyButton     = null!;

        private static readonly Color HeaderColor = Color.FromArgb(0x1E, 0x3A, 0x5F);
        private static readonly Color AccentColor = Color.FromArgb(0x2E, 0x6D, 0xA4);

        public DisplaySettingsPanel()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            BackColor = Color.FromArgb(0xF5, 0xF5, 0xF5);
            Padding   = new Padding(8);

            // ── Header ──────────────────────────────────────────────────────
            var header = new Label
            {
                Text      = "表示設定",
                Dock      = DockStyle.Top,
                Height    = 36,
                BackColor = HeaderColor,
                ForeColor = Color.White,
                Font      = new Font("Yu Gothic UI", 10f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // ── Resolution ───────────────────────────────────────────────────
            var lblRes = MakeLabel("解像度", 52);
            _resolutionCombo = new ComboBox
            {
                Location      = new Point(8, 76),
                Size          = new Size(184, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _resolutionCombo.Items.AddRange(new object[]
                { "1920×1080", "1280×720", "640×480" });
            _resolutionCombo.SelectedIndex = 0;

            // ── Quality ──────────────────────────────────────────────────────
            _qualityLabel = MakeLabel("品質: 80", 118);
            _qualitySlider = new TrackBar
            {
                Location  = new Point(8, 142),
                Size      = new Size(184, 36),
                Minimum   = 1,
                Maximum   = 100,
                Value     = 80,
                TickFrequency = 10
            };
            _qualitySlider.ValueChanged += (_, __) =>
                _qualityLabel.Text = $"品質: {_qualitySlider.Value}";

            // ── FPS ──────────────────────────────────────────────────────────
            var lblFps = MakeLabel("FPS", 192);
            _fpsCombo = new ComboBox
            {
                Location      = new Point(8, 214),
                Size          = new Size(184, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _fpsCombo.Items.AddRange(new object[] { "60", "30", "15", "10" });
            _fpsCombo.SelectedIndex = 1; // 30 FPS

            // ── Apply button ─────────────────────────────────────────────────
            _applyButton = new Button
            {
                Text      = "適用",
                Location  = new Point(8, 256),
                Size      = new Size(184, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = AccentColor,
                ForeColor = Color.White,
                Font      = new Font("Yu Gothic UI", 9.5f),
                Cursor    = Cursors.Hand
            };
            _applyButton.FlatAppearance.BorderSize = 0;
            _applyButton.Click += OnApply;

            Controls.Add(header);
            Controls.Add(lblRes);
            Controls.Add(_resolutionCombo);
            Controls.Add(_qualityLabel);
            Controls.Add(_qualitySlider);
            Controls.Add(lblFps);
            Controls.Add(_fpsCombo);
            Controls.Add(_applyButton);

            ResumeLayout(false);
        }

        private static Label MakeLabel(string text, int top)
        {
            return new Label
            {
                Text     = text,
                Location = new Point(8, top),
                Size     = new Size(184, 20),
                ForeColor = Color.FromArgb(0x44, 0x44, 0x44)
            };
        }

        private void OnApply(object? sender, EventArgs e)
        {
            var parts = _resolutionCombo.Text.Split('×');
            int width  = parts.Length > 0 && int.TryParse(parts[0].Trim(), out var w) ? w : 1920;
            int height = parts.Length > 1 && int.TryParse(parts[1].Trim(), out var h) ? h : 1080;
            int fps    = int.TryParse(_fpsCombo.Text, out var f) ? f : 30;

            SettingsChanged?.Invoke(this, new DisplaySettings
            {
                Width   = width,
                Height  = height,
                Quality = _qualitySlider.Value,
                Fps     = fps
            });
        }
    }
}
