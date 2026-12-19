using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SoftList
{
    internal class BufferedListView : ListView
    {
        public BufferedListView()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            this.UpdateStyles();
        }
    }

    internal class ListViewColumnSorter : IComparer
    {
        public int Column { get; set; }
        public SortOrder Order { get; set; }

        public ListViewColumnSorter()
        {
            Column = 0;
            Order = SortOrder.Ascending;
        }

        public int Compare(object x, object y)
        {
            ListViewItem itemX = x as ListViewItem;
            ListViewItem itemY = y as ListViewItem;
            if (itemX == null || itemY == null)
            {
                return 0;
            }

            SoftwareItem sx = itemX.Tag as SoftwareItem;
            SoftwareItem sy = itemY.Tag as SoftwareItem;

            int result = 0;
            if (sx != null && sy != null)
            {
                switch (Column)
                {
                    case 0:
                        result = string.Compare(sx.Name, sy.Name, StringComparison.CurrentCultureIgnoreCase);
                        break;
                    case 1:
                        result = string.Compare(sx.Version, sy.Version, StringComparison.OrdinalIgnoreCase);
                        break;
                    case 2:
                        result = string.Compare(sx.Publisher, sy.Publisher, StringComparison.CurrentCultureIgnoreCase);
                        break;
                    case 3:
                        result = string.Compare(sx.Source, sy.Source, StringComparison.CurrentCultureIgnoreCase);
                        break;
                    case 4:
                        result = sx.SizeKB.CompareTo(sy.SizeKB);
                        break;
                    case 5:
                        result = string.Compare(sx.InstallDate, sy.InstallDate, StringComparison.OrdinalIgnoreCase);
                        break;
                    case 6:
                        result = string.Compare(sx.OfficialUrl, sy.OfficialUrl, StringComparison.OrdinalIgnoreCase);
                        break;
                    default:
                        result = string.Compare(sx.Name, sy.Name, StringComparison.CurrentCultureIgnoreCase);
                        break;
                }
            }

            if (Order == SortOrder.Descending)
            {
                return -result;
            }
            return result;
        }
    }

    public class MainForm : Form
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private readonly List<SoftwareItem> _allItems = new List<SoftwareItem>();
        private readonly List<SoftwareItem> _portableItems = new List<SoftwareItem>();
        private readonly ListViewColumnSorter _sorter = new ListViewColumnSorter();
        private readonly string[] _columnBaseTitles = new string[]
        {
            "软件名称",
            "版本",
            "发布商",
            "来源",
            "大小",
            "安装日期",
            "官网链接"
        };

        private bool _isPopulating;
        private bool _isScanning;
        private float _dpiScale = 1.0F;
        private long _lastElapsedMs;
        private int _lastRawCount;
        private DateTime _lastScannedAt = DateTime.Now;

        private Label _lblStats;
        private TextBox _txtSearch;
        private Button _btnClearSearch;
        private ComboBox _cmbSource;
        private CheckBox _chkShowSystem;
        private Button _btnRefresh;
        private Button _btnScanPortable;
        private Button _btnSelectAll;
        private Button _btnInvertSelect;
        private BufferedListView _listView;
        private Label _lblSelected;
        private Button _btnExportHtml;
        private Button _btnExportMd;
        private Button _btnExportCsv;
        private Button _btnExportTxt;
        private Button _btnExportBat;
        private ContextMenuStrip _contextMenu;
        private Icon _appIcon;

        public MainForm()
        {
            InitializeComponents();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        private void InitializeComponents()
        {
            using (Graphics g = this.CreateGraphics())
            {
                _dpiScale = Math.Max(1.0F, g.DpiX / 96.0F);
            }

            Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
            int initW = Math.Min(S(1160), workArea.Width - 40);
            int initH = Math.Min(S(720), workArea.Height - 40);
            int minW = Math.Min(S(960), workArea.Width - 40);
            int minH = Math.Min(S(560), workArea.Height - 40);

            Font baseFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.Text = "换机软件清单助手 - SoftList";
            this.Font = baseFont;
            this.AutoScaleMode = AutoScaleMode.None;
            this.Size = new Size(initW, initH);
            this.MinimumSize = new Size(minW, minH);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(241, 245, 249);
            _appIcon = CreateAppIcon();
            if (_appIcon != null)
            {
                this.Icon = _appIcon;
            }

            // Colors
            Color brandBlue = Color.FromArgb(37, 99, 235);
            Color borderSlate = Color.FromArgb(226, 232, 240);
            Color textDark = Color.FromArgb(15, 23, 42);
            Color textMuted = Color.FromArgb(100, 116, 139);

            // Top Banner Panel
            TableLayoutPanel topPanel = new TableLayoutPanel();
            topPanel.Dock = DockStyle.Top;
            topPanel.AutoSize = true;
            topPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            topPanel.ColumnCount = 2;
            topPanel.RowCount = 1;
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            topPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            topPanel.BackColor = Color.White;
            topPanel.Padding = new Padding(S(18), S(12), S(18), S(12));
            topPanel.Margin = new Padding(0);
            topPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(borderSlate, 1))
                {
                    e.Graphics.DrawLine(pen, 0, topPanel.Height - 1, topPanel.Width, topPanel.Height - 1);
                }
            };

            FlowLayoutPanel titleStack = new FlowLayoutPanel();
            titleStack.AutoSize = true;
            titleStack.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            titleStack.FlowDirection = FlowDirection.TopDown;
            titleStack.WrapContents = false;
            titleStack.Dock = DockStyle.Fill;
            titleStack.Margin = new Padding(0);

            Label lblTitle = new Label();
            lblTitle.Text = "换机软件清单助手";
            lblTitle.Font = new Font("Microsoft YaHei UI", 14.5F, FontStyle.Bold, GraphicsUnit.Point);
            lblTitle.ForeColor = textDark;
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, S(3));

            Label lblSub = new Label();
            lblSub.Text = "极速扫描本机软件，一键导出新电脑下载清单（离线单文件、零依赖）";
            lblSub.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            lblSub.ForeColor = textMuted;
            lblSub.AutoSize = true;
            lblSub.Margin = new Padding(S(1), 0, 0, 0);

            titleStack.Controls.Add(lblTitle);
            titleStack.Controls.Add(lblSub);

            _lblStats = new Label();
            _lblStats.Text = "正在扫描本机软件...";
            _lblStats.AutoSize = true;
            _lblStats.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            _lblStats.ForeColor = Color.FromArgb(29, 78, 216);
            _lblStats.BackColor = Color.FromArgb(219, 234, 254);
            _lblStats.Padding = new Padding(S(12), S(6), S(12), S(6));
            _lblStats.Margin = new Padding(S(14), 0, 0, 0);
            _lblStats.Anchor = AnchorStyles.Right;

            topPanel.Controls.Add(titleStack, 0, 0);
            topPanel.Controls.Add(_lblStats, 1, 0);

            // Toolbar Panel
            TableLayoutPanel toolbarPanel = new TableLayoutPanel();
            toolbarPanel.Dock = DockStyle.Top;
            toolbarPanel.AutoSize = true;
            toolbarPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            toolbarPanel.ColumnCount = 2;
            toolbarPanel.RowCount = 1;
            toolbarPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            toolbarPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            toolbarPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            toolbarPanel.BackColor = Color.FromArgb(248, 250, 252);
            toolbarPanel.Padding = new Padding(S(16), S(8), S(16), S(8));
            toolbarPanel.Margin = new Padding(0);
            toolbarPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(borderSlate, 1))
                {
                    e.Graphics.DrawLine(pen, 0, toolbarPanel.Height - 1, toolbarPanel.Width, toolbarPanel.Height - 1);
                }
            };

            FlowLayoutPanel leftTools = new FlowLayoutPanel();
            leftTools.AutoSize = true;
            leftTools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            leftTools.WrapContents = true;
            leftTools.FlowDirection = FlowDirection.LeftToRight;
            leftTools.Anchor = AnchorStyles.Left;
            leftTools.Margin = new Padding(0);

            _txtSearch = new TextBox();
            _txtSearch.Width = S(220);
            _txtSearch.Anchor = AnchorStyles.Left;
            _txtSearch.Margin = new Padding(0, S(2), S(3), S(2));
            _txtSearch.TextChanged += delegate(object s, EventArgs e)
            {
                _btnClearSearch.Visible = _txtSearch.Text.Length > 0;
                ApplyFilterAndPopulate();
            };

            _btnClearSearch = new Button();
            _btnClearSearch.Text = "×";
            _btnClearSearch.Size = new Size(S(26), S(26));
            _btnClearSearch.FlatStyle = FlatStyle.Flat;
            _btnClearSearch.FlatAppearance.BorderColor = borderSlate;
            _btnClearSearch.BackColor = Color.White;
            _btnClearSearch.ForeColor = textMuted;
            _btnClearSearch.Anchor = AnchorStyles.Left;
            _btnClearSearch.Margin = new Padding(0, S(2), S(10), S(2));
            _btnClearSearch.Visible = false;
            _btnClearSearch.Cursor = Cursors.Hand;
            _btnClearSearch.Click += delegate(object s, EventArgs e)
            {
                _txtSearch.Text = string.Empty;
                _txtSearch.Focus();
            };

            _cmbSource = new ComboBox();
            _cmbSource.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbSource.Width = S(110);
            _cmbSource.Anchor = AnchorStyles.Left;
            _cmbSource.Margin = new Padding(0, S(2), S(12), S(2));
            _cmbSource.Items.Add("全部来源");
            _cmbSource.Items.Add(SoftwareSource.Desktop);
            _cmbSource.Items.Add(SoftwareSource.Store);
            _cmbSource.Items.Add(SoftwareSource.Portable);
            _cmbSource.SelectedIndex = 0;
            _cmbSource.SelectedIndexChanged += delegate(object s, EventArgs e)
            {
                ApplyFilterAndPopulate();
            };

            _chkShowSystem = new CheckBox();
            _chkShowSystem.Text = "显示系统组件/驱动/运行库";
            _chkShowSystem.AutoSize = true;
            _chkShowSystem.ForeColor = Color.FromArgb(51, 65, 85);
            _chkShowSystem.Anchor = AnchorStyles.Left;
            _chkShowSystem.Margin = new Padding(S(4), S(4), S(8), S(2));
            _chkShowSystem.CheckedChanged += delegate(object s, EventArgs e)
            {
                ApplyFilterAndPopulate();
            };

            leftTools.Controls.Add(_txtSearch);
            leftTools.Controls.Add(_btnClearSearch);
            leftTools.Controls.Add(_cmbSource);
            leftTools.Controls.Add(_chkShowSystem);

            FlowLayoutPanel rightTools = new FlowLayoutPanel();
            rightTools.AutoSize = true;
            rightTools.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            rightTools.WrapContents = false;
            rightTools.FlowDirection = FlowDirection.LeftToRight;
            rightTools.Anchor = AnchorStyles.Right;
            rightTools.Margin = new Padding(S(10), 0, 0, 0);

            _btnRefresh = CreateSecondaryButton("刷新扫描");
            _btnRefresh.Click += delegate(object s, EventArgs e) { StartAsyncScan(); };

            _btnScanPortable = CreateSecondaryButton("+ 扫描绿色软件");
            _btnScanPortable.Click += OnScanPortableClick;

            _btnSelectAll = CreateSecondaryButton("全选");
            _btnSelectAll.Click += OnSelectAllClick;

            _btnInvertSelect = CreateSecondaryButton("反选");
            _btnInvertSelect.Margin = new Padding(0, S(2), 0, S(2));
            _btnInvertSelect.Click += OnInvertSelectClick;

            rightTools.Controls.Add(_btnRefresh);
            rightTools.Controls.Add(_btnScanPortable);
            rightTools.Controls.Add(_btnSelectAll);
            rightTools.Controls.Add(_btnInvertSelect);

            toolbarPanel.Controls.Add(leftTools, 0, 0);
            toolbarPanel.Controls.Add(rightTools, 1, 0);

            // Bottom Export Bar
            TableLayoutPanel bottomPanel = new TableLayoutPanel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.AutoSize = true;
            bottomPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            bottomPanel.ColumnCount = 2;
            bottomPanel.RowCount = 1;
            bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottomPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottomPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bottomPanel.BackColor = Color.White;
            bottomPanel.Padding = new Padding(S(16), S(10), S(16), S(10));
            bottomPanel.Margin = new Padding(0);
            bottomPanel.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(borderSlate, 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, bottomPanel.Width, 0);
                }
            };

            _lblSelected = new Label();
            _lblSelected.AutoSize = true;
            _lblSelected.Anchor = AnchorStyles.Left;
            _lblSelected.Margin = new Padding(0, 0, S(12), 0);
            _lblSelected.ForeColor = Color.FromArgb(51, 65, 85);
            _lblSelected.Text = "已勾选 0 款软件";

            FlowLayoutPanel exportFlow = new FlowLayoutPanel();
            exportFlow.AutoSize = true;
            exportFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            exportFlow.WrapContents = false;
            exportFlow.FlowDirection = FlowDirection.LeftToRight;
            exportFlow.Anchor = AnchorStyles.Right;
            exportFlow.Margin = new Padding(0);

            _btnExportHtml = CreateExportButton("导出网页清单 (.html) ★推荐", true);
            _btnExportHtml.BackColor = brandBlue;
            _btnExportHtml.ForeColor = Color.White;
            _btnExportHtml.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            _btnExportHtml.Margin = new Padding(0, S(1), S(6), S(1));
            _btnExportHtml.Click += delegate(object s, EventArgs e) { ExportWithDialog("html"); };

            _btnExportMd = CreateExportButton("Markdown (.md)", false);
            _btnExportMd.Click += delegate(object s, EventArgs e) { ExportWithDialog("md"); };

            _btnExportCsv = CreateExportButton("Excel (.csv)", false);
            _btnExportCsv.Click += delegate(object s, EventArgs e) { ExportWithDialog("csv"); };

            _btnExportTxt = CreateExportButton("纯文本 (.txt)", false);
            _btnExportTxt.Click += delegate(object s, EventArgs e) { ExportWithDialog("txt"); };

            _btnExportBat = CreateExportButton("Winget脚本 (.bat)", false);
            _btnExportBat.Margin = new Padding(0, S(1), 0, S(1));
            _btnExportBat.Click += delegate(object s, EventArgs e) { ExportWithDialog("bat"); };

            exportFlow.Controls.Add(_btnExportHtml);
            exportFlow.Controls.Add(_btnExportMd);
            exportFlow.Controls.Add(_btnExportCsv);
            exportFlow.Controls.Add(_btnExportTxt);
            exportFlow.Controls.Add(_btnExportBat);

            bottomPanel.Controls.Add(_lblSelected, 0, 0);
            bottomPanel.Controls.Add(exportFlow, 1, 0);

            // ListView Container
            Panel listContainer = new Panel();
            listContainer.Dock = DockStyle.Fill;
            listContainer.Padding = new Padding(S(14), S(10), S(14), S(10));
            listContainer.BackColor = Color.FromArgb(241, 245, 249);

            _listView = new BufferedListView();
            _listView.Dock = DockStyle.Fill;
            _listView.View = View.Details;
            _listView.CheckBoxes = true;
            _listView.FullRowSelect = true;
            _listView.GridLines = true;
            _listView.HideSelection = false;
            _listView.BorderStyle = BorderStyle.FixedSingle;
            _listView.BackColor = Color.White;
            _listView.ForeColor = textDark;
            _listView.ListViewItemSorter = _sorter;

            _listView.Columns.Add(_columnBaseTitles[0] + " ▲", S(280), HorizontalAlignment.Left);
            _listView.Columns.Add(_columnBaseTitles[1], S(105), HorizontalAlignment.Left);
            _listView.Columns.Add(_columnBaseTitles[2], S(180), HorizontalAlignment.Left);
            _listView.Columns.Add(_columnBaseTitles[3], S(84), HorizontalAlignment.Center);
            _listView.Columns.Add(_columnBaseTitles[4], S(88), HorizontalAlignment.Right);
            _listView.Columns.Add(_columnBaseTitles[5], S(100), HorizontalAlignment.Center);
            _listView.Columns.Add(_columnBaseTitles[6], S(220), HorizontalAlignment.Left);

            _listView.ItemChecked += OnListViewItemChecked;
            _listView.ColumnClick += OnListViewColumnClick;
            _listView.DoubleClick += delegate(object s, EventArgs e) { OpenSelectedItemUrl(); };

            BuildContextMenu();
            _listView.ContextMenuStrip = _contextMenu;

            listContainer.Controls.Add(_listView);

            // Add controls in proper docking order
            this.Controls.Add(listContainer);
            this.Controls.Add(toolbarPanel);
            this.Controls.Add(topPanel);
            this.Controls.Add(bottomPanel);

            this.HandleCreated += delegate(object s, EventArgs e)
            {
                try
                {
                    SendMessage(_txtSearch.Handle, EM_SETCUEBANNER, (IntPtr)1, "搜索软件名 / 发布商 / 路径...");
                }
                catch
                {
                }
            };

            this.Shown += delegate(object s, EventArgs e)
            {
                StartAsyncScan();
            };
        }

        private Button CreateSecondaryButton(string text)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.Padding = new Padding(S(8), S(3), S(8), S(3));
            btn.MinimumSize = new Size(S(54), S(30));
            btn.Anchor = AnchorStyles.Left;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(226, 232, 240);
            btn.BackColor = Color.White;
            btn.ForeColor = Color.FromArgb(30, 41, 59);
            btn.Cursor = Cursors.Hand;
            btn.Margin = new Padding(0, S(2), S(6), S(2));
            return btn;
        }

        private Button CreateExportButton(string text, bool primary)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.Padding = new Padding(S(10), S(5), S(10), S(5));
            btn.MinimumSize = new Size(S(88), S(36));
            btn.Anchor = AnchorStyles.Left;
            btn.FlatStyle = FlatStyle.Flat;
            btn.Cursor = Cursors.Hand;
            btn.Margin = new Padding(0, S(1), S(6), S(1));
            if (primary)
            {
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
                btn.BackColor = Color.FromArgb(37, 99, 235);
                btn.ForeColor = Color.White;
            }
            else
            {
                btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
                btn.BackColor = Color.White;
                btn.ForeColor = Color.FromArgb(30, 41, 59);
            }
            return btn;
        }

        private void BuildContextMenu()
        {
            _contextMenu = new ContextMenuStrip();

            ToolStripMenuItem miOpenUrl = new ToolStripMenuItem("打开官网 / 搜索下载");
            miOpenUrl.Click += delegate(object s, EventArgs e) { OpenSelectedItemUrl(); };

            ToolStripMenuItem miOpenDir = new ToolStripMenuItem("打开安装目录");
            miOpenDir.Click += delegate(object s, EventArgs e) { OpenSelectedItemDir(); };

            ToolStripMenuItem miCopyName = new ToolStripMenuItem("复制软件名称");
            miCopyName.Click += delegate(object s, EventArgs e) { CopySelectedItemName(); };

            ToolStripMenuItem miCopyUrl = new ToolStripMenuItem("复制官网链接");
            miCopyUrl.Click += delegate(object s, EventArgs e) { CopySelectedItemUrl(); };

            ToolStripMenuItem miToggleCheck = new ToolStripMenuItem("勾选 / 取消勾选");
            miToggleCheck.Click += delegate(object s, EventArgs e) { ToggleSelectedItemCheck(); };

            _contextMenu.Items.Add(miOpenUrl);
            _contextMenu.Items.Add(miOpenDir);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(miCopyName);
            _contextMenu.Items.Add(miCopyUrl);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(miToggleCheck);

            _contextMenu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                SoftwareItem item = GetFocusedItem();
                if (item == null)
                {
                    e.Cancel = true;
                    return;
                }
                miOpenDir.Enabled = !string.IsNullOrEmpty(item.InstallLocation) && Directory.Exists(item.InstallLocation);
                miCopyUrl.Enabled = !string.IsNullOrEmpty(item.OfficialUrl);
            };
        }

        private void StartAsyncScan()
        {
            if (_isScanning)
            {
                return;
            }
            _isScanning = true;
            _btnRefresh.Enabled = false;
            _lblStats.Text = "正在极速扫描...";

            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                ScanResult result = SoftwareScanner.ScanInstalled(true);
                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    return;
                }
                this.BeginInvoke(new MethodInvoker(delegate()
                {
                    _allItems.Clear();
                    _allItems.AddRange(result.AllItems);
                    for (int i = 0; i < _portableItems.Count; i++)
                    {
                        _allItems.Add(_portableItems[i]);
                    }
                    _lastElapsedMs = result.ElapsedMs;
                    _lastRawCount = result.RawScannedCount;
                    _lastScannedAt = result.ScannedAt;
                    _isScanning = false;
                    _btnRefresh.Enabled = true;
                    ApplyFilterAndPopulate();
                    UpdateStatsBadge();
                }));
            });
        }

        private void OnScanPortableClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择存放绿色/免安装软件的文件夹（将快速扫描两层子目录中的 .exe）";
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string folder = dlg.SelectedPath;
                Stopwatch sw = Stopwatch.StartNew();
                List<SoftwareItem> found = SoftwareScanner.ScanPortableFolder(folder);
                sw.Stop();

                int added = 0;
                for (int i = 0; i < found.Count; i++)
                {
                    SoftwareItem candidate = found[i];
                    bool exists = false;
                    for (int j = 0; j < _portableItems.Count; j++)
                    {
                        if (string.Equals(_portableItems[j].Name, candidate.Name, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(_portableItems[j].InstallLocation, candidate.InstallLocation, StringComparison.OrdinalIgnoreCase))
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        _portableItems.Add(candidate);
                        _allItems.Add(candidate);
                        added++;
                    }
                }

                ApplyFilterAndPopulate();
                UpdateStatsBadge();

                MessageBox.Show(
                    this,
                    string.Format("扫描完成（耗时 {0} ms）：\n共发现 {1} 个绿色软件，本次新增 {2} 款到清单中。", sw.ElapsedMilliseconds, found.Count, added),
                    "扫描绿色软件",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void ApplyFilterAndPopulate()
        {
            string query = (_txtSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
            string selectedSource = _cmbSource.SelectedIndex > 0 ? _cmbSource.SelectedItem.ToString() : string.Empty;
            bool showSystem = _chkShowSystem.Checked;

            _isPopulating = true;
            _listView.BeginUpdate();
            try
            {
                _listView.Items.Clear();

                List<ListViewItem> buffer = new List<ListViewItem>(_allItems.Count);
                for (int i = 0; i < _allItems.Count; i++)
                {
                    SoftwareItem item = _allItems[i];
                    if (!showSystem && item.IsNoise)
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(selectedSource) && item.Source != selectedSource)
                    {
                        continue;
                    }
                    if (query.Length > 0)
                    {
                        bool match =
                            item.Name.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) >= 0 ||
                            item.Publisher.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) >= 0 ||
                            item.InstallLocation.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) >= 0 ||
                            item.Version.ToLowerInvariant().IndexOf(query, StringComparison.Ordinal) >= 0;
                        if (!match)
                        {
                            continue;
                        }
                    }

                    ListViewItem lvi = new ListViewItem(item.Name);
                    lvi.SubItems.Add(item.Version);
                    lvi.SubItems.Add(item.Publisher);
                    lvi.SubItems.Add(item.Source);
                    lvi.SubItems.Add(item.SizeDisplay);
                    lvi.SubItems.Add(item.InstallDate);
                    lvi.SubItems.Add(item.OfficialUrl);
                    lvi.Tag = item;
                    lvi.Checked = item.Selected;

                    if (item.IsNoise)
                    {
                        lvi.ForeColor = Color.FromArgb(148, 163, 184);
                    }
                    else if (item.Source == SoftwareSource.Store)
                    {
                        lvi.ForeColor = Color.FromArgb(88, 28, 135);
                    }
                    else if (item.Source == SoftwareSource.Portable)
                    {
                        lvi.ForeColor = Color.FromArgb(146, 64, 14);
                    }

                    buffer.Add(lvi);
                }

                _listView.Items.AddRange(buffer.ToArray());
                _listView.Sort();
            }
            finally
            {
                _listView.EndUpdate();
                _isPopulating = false;
            }

            UpdateSelectedCountLabel();
        }

        private void OnListViewItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_isPopulating)
            {
                return;
            }
            SoftwareItem item = e.Item.Tag as SoftwareItem;
            if (item != null)
            {
                item.Selected = e.Item.Checked;
            }
            UpdateSelectedCountLabel();
        }

        private void OnListViewColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == _sorter.Column)
            {
                _sorter.Order = _sorter.Order == SortOrder.Ascending ? SortOrder.Descending : SortOrder.Ascending;
            }
            else
            {
                _sorter.Column = e.Column;
                _sorter.Order = e.Column == 4 ? SortOrder.Descending : SortOrder.Ascending;
            }

            for (int i = 0; i < _listView.Columns.Count; i++)
            {
                if (i == _sorter.Column)
                {
                    string arrow = _sorter.Order == SortOrder.Ascending ? " ▲" : " ▼";
                    _listView.Columns[i].Text = _columnBaseTitles[i] + arrow;
                }
                else
                {
                    _listView.Columns[i].Text = _columnBaseTitles[i];
                }
            }

            _listView.Sort();
        }

        private void OnSelectAllClick(object sender, EventArgs e)
        {
            _isPopulating = true;
            _listView.BeginUpdate();
            try
            {
                for (int i = 0; i < _listView.Items.Count; i++)
                {
                    ListViewItem lvi = _listView.Items[i];
                    lvi.Checked = true;
                    SoftwareItem item = lvi.Tag as SoftwareItem;
                    if (item != null)
                    {
                        item.Selected = true;
                    }
                }
            }
            finally
            {
                _listView.EndUpdate();
                _isPopulating = false;
            }
            UpdateSelectedCountLabel();
        }

        private void OnInvertSelectClick(object sender, EventArgs e)
        {
            _isPopulating = true;
            _listView.BeginUpdate();
            try
            {
                for (int i = 0; i < _listView.Items.Count; i++)
                {
                    ListViewItem lvi = _listView.Items[i];
                    bool next = !lvi.Checked;
                    lvi.Checked = next;
                    SoftwareItem item = lvi.Tag as SoftwareItem;
                    if (item != null)
                    {
                        item.Selected = next;
                    }
                }
            }
            finally
            {
                _listView.EndUpdate();
                _isPopulating = false;
            }
            UpdateSelectedCountLabel();
        }

        private void UpdateStatsBadge()
        {
            int userCount = 0;
            for (int i = 0; i < _allItems.Count; i++)
            {
                if (!_allItems[i].IsNoise)
                {
                    userCount++;
                }
            }
            _lblStats.Text = string.Format("常用软件 {0} 款  ·  总扫描 {1} 项  ·  耗时 {2} ms", userCount, _lastRawCount, _lastElapsedMs);
        }

        private void UpdateSelectedCountLabel()
        {
            int selectedTotal = 0;
            for (int i = 0; i < _allItems.Count; i++)
            {
                if (_allItems[i].Selected)
                {
                    selectedTotal++;
                }
            }
            _lblSelected.Text = string.Format("已勾选 {0} 款软件（当前列表 {1} 款）", selectedTotal, _listView.Items.Count);
        }

        private List<SoftwareItem> GetSelectedItems()
        {
            List<SoftwareItem> list = new List<SoftwareItem>();
            for (int i = 0; i < _allItems.Count; i++)
            {
                if (_allItems[i].Selected)
                {
                    list.Add(_allItems[i]);
                }
            }
            list.Sort(delegate(SoftwareItem a, SoftwareItem b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        private void ExportWithDialog(string format)
        {
            List<SoftwareItem> selected = GetSelectedItems();
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "请至少勾选一款要导出的软件。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmm");
            string filter;
            string defaultExt;
            string defaultName = string.Format("软件清单_{0}_{1}", Environment.MachineName, stamp);

            switch (format)
            {
                case "html":
                    filter = "交互式网页清单 (*.html)|*.html";
                    defaultExt = ".html";
                    break;
                case "md":
                    filter = "Markdown 清单 (*.md)|*.md";
                    defaultExt = ".md";
                    break;
                case "csv":
                    filter = "Excel CSV 表格 (*.csv)|*.csv";
                    defaultExt = ".csv";
                    break;
                case "txt":
                    filter = "纯文本清单 (*.txt)|*.txt";
                    defaultExt = ".txt";
                    break;
                case "bat":
                    filter = "Winget 自动安装脚本 (*.bat)|*.bat";
                    defaultExt = ".bat";
                    defaultName = string.Format("一键安装软件_{0}_{1}", Environment.MachineName, stamp);
                    break;
                default:
                    return;
            }

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = filter;
                dlg.FileName = defaultName + defaultExt;
                dlg.RestoreDirectory = true;
                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                string path = dlg.FileName;
                try
                {
                    DateTime now = DateTime.Now;
                    switch (format)
                    {
                        case "html":
                            Exporter.ExportHtml(path, selected, Environment.MachineName, now);
                            break;
                        case "md":
                            Exporter.ExportMarkdown(path, selected, Environment.MachineName, now);
                            break;
                        case "csv":
                            Exporter.ExportCsv(path, selected);
                            break;
                        case "txt":
                            Exporter.ExportTxt(path, selected, Environment.MachineName, now);
                            break;
                        case "bat":
                            Exporter.ExportWingetScript(path, selected, Environment.MachineName, now);
                            break;
                    }

                    DialogResult openAsk = MessageBox.Show(
                        this,
                        string.Format("已成功导出 {0} 款软件至：\n{1}\n\n是否立即打开该文件？（选“否”仅打开所在文件夹）", selected.Count, path),
                        "导出成功",
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Information);

                    if (openAsk == DialogResult.Yes)
                    {
                        SafeOpen(path);
                    }
                    else if (openAsk == DialogResult.No)
                    {
                        SafeOpenExplorerSelect(path);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "导出失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private SoftwareItem GetFocusedItem()
        {
            if (_listView.SelectedItems.Count == 0)
            {
                return null;
            }
            return _listView.SelectedItems[0].Tag as SoftwareItem;
        }

        private void OpenSelectedItemUrl()
        {
            SoftwareItem item = GetFocusedItem();
            if (item == null)
            {
                return;
            }
            string url = !string.IsNullOrEmpty(item.OfficialUrl) ? item.OfficialUrl : item.GetSearchDownloadUrl();
            SafeOpen(url);
        }

        private void OpenSelectedItemDir()
        {
            SoftwareItem item = GetFocusedItem();
            if (item == null || string.IsNullOrEmpty(item.InstallLocation) || !Directory.Exists(item.InstallLocation))
            {
                return;
            }
            SafeOpen(item.InstallLocation);
        }

        private void CopySelectedItemName()
        {
            SoftwareItem item = GetFocusedItem();
            if (item == null)
            {
                return;
            }
            try
            {
                Clipboard.SetText(item.Name);
            }
            catch
            {
            }
        }

        private void CopySelectedItemUrl()
        {
            SoftwareItem item = GetFocusedItem();
            if (item == null || string.IsNullOrEmpty(item.OfficialUrl))
            {
                return;
            }
            try
            {
                Clipboard.SetText(item.OfficialUrl);
            }
            catch
            {
            }
        }

        private void ToggleSelectedItemCheck()
        {
            if (_listView.SelectedItems.Count == 0)
            {
                return;
            }
            foreach (ListViewItem lvi in _listView.SelectedItems)
            {
                lvi.Checked = !lvi.Checked;
            }
        }

        private static void SafeOpen(string target)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = target;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void SafeOpenExplorerSelect(string filePath)
        {
            try
            {
                Process.Start("explorer.exe", string.Format("/select,\"{0}\"", filePath));
            }
            catch
            {
            }
        }

        private static Icon CreateAppIcon()
        {
            try
            {
                using (Bitmap bmp = new Bitmap(32, 32))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);

                    using (GraphicsPath path = RoundedRect(new Rectangle(1, 1, 30, 30), 7))
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        new Point(0, 0),
                        new Point(32, 32),
                        Color.FromArgb(37, 99, 235),
                        Color.FromArgb(79, 70, 229)))
                    {
                        g.FillPath(brush, path);
                    }

                    using (Pen whitePen = new Pen(Color.White, 2.3F))
                    {
                        whitePen.StartCap = LineCap.Round;
                        whitePen.EndCap = LineCap.Round;
                        whitePen.LineJoin = LineJoin.Round;

                        // Three checklist rows
                        int[] ys = new int[] { 10, 16, 22 };
                        for (int i = 0; i < ys.Length; i++)
                        {
                            int y = ys[i];
                            g.DrawLine(whitePen, 14, y, 24, y);
                        }
                        // Checkmarks / dots
                        using (Brush dotBrush = new SolidBrush(Color.White))
                        {
                            g.FillEllipse(dotBrush, 8, 8.5F, 3.2F, 3.2F);
                            g.FillEllipse(dotBrush, 8, 14.5F, 3.2F, 3.2F);
                            g.FillEllipse(dotBrush, 8, 20.5F, 3.2F, 3.2F);
                        }
                    }

                    IntPtr hIcon = bmp.GetHicon();
                    return Icon.FromHandle(hIcon);
                }
            }
            catch
            {
                return null;
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
