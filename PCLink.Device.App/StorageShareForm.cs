using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCLink.Core.Storage;

namespace PCLink.Device.App
{
    public class StorageShareForm : Form
    {
        // ── Services ────────────────────────────────────────────────────────────
        private readonly iScsiTargetManager _targetManager;

        // ── Header ──────────────────────────────────────────────────────────────
        private Panel  _headerPanel  = null!;
        private Label  _titleLabel   = null!;

        // ── Left: path list ─────────────────────────────────────────────────────
        private GroupBox _pathGroup   = null!;
        private ListBox  _pathListBox = null!;
        private Button   _addButton   = null!;
        private Button   _removeButton = null!;

        // ── Right: active targets ───────────────────────────────────────────────
        private GroupBox     _targetGroup = null!;
        private DataGridView _targetGrid  = null!;

        // ── Bottom ──────────────────────────────────────────────────────────────
        private Button _startButton = null!;
        private Button _stopButton  = null!;
        private Label  _statusLabel = null!;
        private Panel  _bottomPanel = null!;

        // ── Colors ──────────────────────────────────────────────────────────────
        private static readonly Color HeaderColor  = Color.FromArgb(0x1E, 0x3A, 0x5F);
        private static readonly Color AccentColor  = Color.FromArgb(0x2E, 0x6D, 0xA4);
        private static readonly Color BodyColor    = Color.White;
        private static readonly Color TextOnHeader = Color.White;

        public StorageShareForm(iScsiTargetManager targetManager = null)
        {
            _targetManager = targetManager ?? new iScsiTargetManager();
            InitializeComponent();
        }

        // ── UI Construction ─────────────────────────────────────────────────────

        private void InitializeComponent()
        {
            SuspendLayout();

            Text            = "PCLink ─ ストレージ共有設定";
            Size            = new Size(860, 600);
            MinimumSize     = new Size(700, 480);
            BackColor       = BodyColor;
            Font            = new Font("Yu Gothic UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            StartPosition   = FormStartPosition.CenterScreen;

            BuildHeader();
            BuildPathGroup();
            BuildTargetGroup();
            BuildBottom();
            WireEvents();

            ResumeLayout(false);
            PerformLayout();
        }

        private void BuildHeader()
        {
            _headerPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 52,
                BackColor = HeaderColor
            };

            _titleLabel = new Label
            {
                Text      = "  ストレージ共有設定",
                Dock      = DockStyle.Fill,
                ForeColor = TextOnHeader,
                Font      = new Font("Yu Gothic UI", 14f, FontStyle.Bold, GraphicsUnit.Point),
                TextAlign = ContentAlignment.MiddleLeft,
                Image     = SystemIcons.Application.ToBitmap(),
                ImageAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(8, 0, 0, 0)
            };

            _headerPanel.Controls.Add(_titleLabel);
            Controls.Add(_headerPanel);
        }

        private void BuildPathGroup()
        {
            _pathGroup = new GroupBox
            {
                Text     = "共有するドライブ / フォルダ",
                Location = new Point(12, 68),
                Size     = new Size(390, 430),
                Anchor   = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom,
                BackColor = BodyColor
            };

            _pathListBox = new ListBox
            {
                Location      = new Point(8, 24),
                Size          = new Size(374, 350),
                Anchor        = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right,
                BorderStyle   = BorderStyle.FixedSingle,
                Font          = new Font("Consolas", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
                IntegralHeight = false
            };

            _addButton    = MakeFlatButton("追加 (+)", new Point(8,   388), new Size(180, 32));
            _removeButton = MakeFlatButton("削除 (−)", new Point(200, 388), new Size(180, 32));
            _removeButton.BackColor = Color.FromArgb(0xC0, 0x39, 0x2B);

            _pathGroup.Controls.Add(_pathListBox);
            _pathGroup.Controls.Add(_addButton);
            _pathGroup.Controls.Add(_removeButton);
            Controls.Add(_pathGroup);
        }

        private void BuildTargetGroup()
        {
            _targetGroup = new GroupBox
            {
                Text     = "共有中のターゲット",
                Location = new Point(414, 68),
                Size     = new Size(420, 430),
                Anchor   = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                BackColor = BodyColor
            };

            _targetGrid = new DataGridView
            {
                Location          = new Point(8, 24),
                Size              = new Size(404, 398),
                Anchor            = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                BackgroundColor   = BodyColor,
                BorderStyle       = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly          = true,
                SelectionMode     = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = HeaderColor,
                    ForeColor = TextOnHeader,
                    Font      = new Font("Yu Gothic UI", 9f, FontStyle.Bold, GraphicsUnit.Point)
                },
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(0xDD, 0xDD, 0xDD)
            };

            _targetGrid.Columns.Add(new DataGridViewTextBoxColumn
                { Name = "Iqn",    HeaderText = "IQN",    FillWeight = 50 });
            _targetGrid.Columns.Add(new DataGridViewTextBoxColumn
                { Name = "Path",   HeaderText = "パス",   FillWeight = 30 });
            _targetGrid.Columns.Add(new DataGridViewTextBoxColumn
                { Name = "Status", HeaderText = "状態",   FillWeight = 20 });

            _targetGroup.Controls.Add(_targetGrid);
            Controls.Add(_targetGroup);
        }

        private void BuildBottom()
        {
            _bottomPanel = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 52,
                BackColor = Color.FromArgb(0xF5, 0xF5, 0xF5),
                Padding   = new Padding(8, 0, 8, 0)
            };

            _startButton = MakeFlatButton("共有開始", new Point(8, 10), new Size(130, 32));
            _startButton.BackColor = Color.FromArgb(0x27, 0xAE, 0x60);

            _stopButton = MakeFlatButton("共有停止", new Point(148, 10), new Size(130, 32));
            _stopButton.BackColor = Color.FromArgb(0xC0, 0x39, 0x2B);
            _stopButton.Enabled   = false;

            _statusLabel = new Label
            {
                Location  = new Point(295, 14),
                Size      = new Size(540, 24),
                Anchor    = AnchorStyles.Left | AnchorStyles.Right,
                Text      = "待機中",
                ForeColor = Color.FromArgb(0x44, 0x44, 0x44),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _bottomPanel.Controls.Add(_startButton);
            _bottomPanel.Controls.Add(_stopButton);
            _bottomPanel.Controls.Add(_statusLabel);
            Controls.Add(_bottomPanel);
        }

        private static Button MakeFlatButton(string text, Point location, Size size)
        {
            return new Button
            {
                Text      = text,
                Location  = location,
                Size      = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = AccentColor,
                ForeColor = Color.White,
                Font      = new Font("Yu Gothic UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
                Cursor    = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        // ── Event Wiring ─────────────────────────────────────────────────────────

        private void WireEvents()
        {
            _addButton.Click    += OnAddClick;
            _removeButton.Click += OnRemoveClick;
            _startButton.Click  += async (s, e) => await OnStartClickAsync();
            _stopButton.Click   += async (s, e) => await OnStopClickAsync();
            Load                += async (s, e) => await RefreshTargetGridAsync();
        }

        // ── Event Handlers ───────────────────────────────────────────────────────

        private void OnAddClick(object? sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog
            {
                Description = "共有するドライブまたはフォルダを選択してください",
                ShowNewFolderButton = false
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var path = dlg.SelectedPath;
                    if (!_pathListBox.Items.Contains(path))
                        _pathListBox.Items.Add(path);
                }
            }
        }

        private void OnRemoveClick(object? sender, EventArgs e)
        {
            if (_pathListBox.SelectedIndex >= 0)
                _pathListBox.Items.RemoveAt(_pathListBox.SelectedIndex);
        }

        private async Task OnStartClickAsync()
        {
            if (_pathListBox.Items.Count == 0)
            {
                MessageBox.Show("共有するパスを追加してください。", "PCLink",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetStatus("共有を開始しています...", AccentColor);
            _startButton.Enabled = false;

            try
            {
                if (!await _targetManager.IsTargetServiceAvailableAsync())
                {
                    MessageBox.Show(
                        "iSCSI Target サービスが見つかりません。\n" +
                        "Windows Server の iSCSI ターゲットサーバー機能、または\n" +
                        "StarWind Virtual SAN (無料版) をインストールしてください。",
                        "PCLink ─ サービスエラー",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    SetStatus("サービスが利用できません", Color.DarkRed);
                    _startButton.Enabled = true;
                    return;
                }

                int created = 0;
                foreach (string path in _pathListBox.Items)
                {
                    var name = System.IO.Path.GetFileName(path.TrimEnd('\\', '/'))
                               ?? $"share{created}";
                    if (string.IsNullOrEmpty(name)) name = $"share{created}";

                    await _targetManager.CreateTargetAsync(name, path);
                    created++;
                }

                await RefreshTargetGridAsync();
                _stopButton.Enabled  = true;
                SetStatus($"{created} 件のターゲットを共有しました", Color.DarkGreen);
            }
            catch (Exception ex)
            {
                SetStatus($"エラー: {ex.Message}", Color.DarkRed);
                _startButton.Enabled = true;
            }
        }

        private async Task OnStopClickAsync()
        {
            SetStatus("共有を停止しています...", AccentColor);
            _stopButton.Enabled = false;

            try
            {
                var targets = (await _targetManager.GetActiveTargetsAsync()).ToList();
                foreach (var t in targets)
                    await _targetManager.RemoveTargetAsync(t.Iqn);

                await RefreshTargetGridAsync();
                _startButton.Enabled = true;
                SetStatus("共有を停止しました", Color.FromArgb(0x44, 0x44, 0x44));
            }
            catch (Exception ex)
            {
                SetStatus($"停止エラー: {ex.Message}", Color.DarkRed);
                _stopButton.Enabled = true;
            }
        }

        private async Task RefreshTargetGridAsync()
        {
            try
            {
                var targets = (await _targetManager.GetActiveTargetsAsync()).ToList();

                _targetGrid.Rows.Clear();
                foreach (var t in targets)
                {
                    _targetGrid.Rows.Add(
                        t.Iqn,
                        t.DrivePath,
                        t.IsActive ? "共有中" : "停止中");
                }

                if (targets.Count > 0)
                    ColourGridRows();
            }
            catch { /* サービス未起動時は無視 */ }
        }

        private void ColourGridRows()
        {
            for (int i = 0; i < _targetGrid.Rows.Count; i++)
            {
                var row = _targetGrid.Rows[i];
                var status = row.Cells["Status"].Value?.ToString();
                row.DefaultCellStyle.ForeColor =
                    status == "共有中" ? Color.DarkGreen : Color.DarkRed;
                row.DefaultCellStyle.BackColor =
                    i % 2 == 0 ? BodyColor : Color.FromArgb(0xF7, 0xF9, 0xFF);
            }
        }

        private void SetStatus(string text, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetStatus(text, color)));
                return;
            }
            _statusLabel.Text      = text;
            _statusLabel.ForeColor = color;
        }
    }
}
