using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;
using Student_Dashboard;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;
using StudentComplaintTracking.Network;
using StudentComplaintTracking.Reports;

namespace StudentComplaintTracking.Forms
{
    /// <summary>
    /// Admin dashboard: summary cards, charts and recent complaints.
    /// Every number, chart and row is calculated from the database each time the screen is shown.
    /// </summary>
    public partial class AdminDashboardForm : Form
    {
        private readonly WinFormsApp1.LoginForm _loginForm;
        private ManageComplaintsForm? _manageComplaintsForm;
        private ReportCenterForm? _reportForm;
        private ServerForm? _serverForm;
        private readonly Button _btnReports = new Button();
        private readonly Button _btnLiveServer = new Button();
        private readonly Label _lblServerState = new Label();
        private int _loadVersion;

        /// <summary>Data binding: the "Recent Complaints" grid shows this BindingSource.</summary>
        private readonly BindingSource _recentSource = new BindingSource();

        // Statistics loaded from the database (used by the cards, the charts and the print report)
        private List<KeyValuePair<string, int>> _statusCounts = new List<KeyValuePair<string, int>>();
        private List<KeyValuePair<string, int>> _categoryCounts = new List<KeyValuePair<string, int>>();

        /// <summary>Extra statistics (average resolution time, most frequent category) next to the title.</summary>
        private readonly Label _lblInsights = new Label();

        public AdminDashboardForm(WinFormsApp1.LoginForm loginForm)
        {
            _loginForm = loginForm;
            InitializeComponent();
            SetupGrid();
            SetupInsightsLabel();
            SetupGraphics();
            SetupToolButtons();

            // Reload every time the dashboard becomes visible (for example when coming back
            // from Manage Complaints), so it always shows the latest database state.
            VisibleChanged += async (s, e) => { if (Visible) await LoadDataAsync(); };
        }

        // ───────────── Database ─────────────

        /// <summary>Connects the grid columns to the fields of the DataTable (data binding).</summary>
        private void SetupGrid()
        {
            dgvRecent.AutoGenerateColumns = false;
            colRecentId.DataPropertyName = "Code";
            colRecentTitle.DataPropertyName = "Title";
            colRecentStudent.DataPropertyName = "StudentName";
            colRecentCategory.DataPropertyName = "Category";
            colRecentStatus.DataPropertyName = "Status";
            colRecentPriority.DataPropertyName = "Priority";
            colRecentDate.DataPropertyName = "SubmittedAt";
            colRecentDate.DefaultCellStyle.Format = "dd/MM/yyyy";
            dgvRecent.DataSource = _recentSource;
        }

        private void SetupInsightsLabel()
        {
            _lblInsights.AutoSize = false;
            _lblInsights.Size = new Size(470, 24);
            _lblInsights.Location = new Point(Math.Max(0, lblTitle.Width - _lblInsights.Width - 8), 18);
            _lblInsights.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblInsights.TextAlign = ContentAlignment.MiddleRight;
            _lblInsights.Font = new Font("Segoe UI", 9.5F);
            _lblInsights.ForeColor = Color.FromArgb(71, 85, 105);
            lblTitle.Controls.Add(_lblInsights);
        }

        /// <summary>Reads the recent complaints and all statistics from the database and refreshes the screen.</summary>
        private async Task LoadDataAsync()
        {
            int version = ++_loadVersion;
            _lblInsights.Text = "Loading statistics...";

            try
            {
                var data = await Task.Run(() => new
                {
                    Recent = ComplaintRepository.Search(null, null, null, null, 8),
                    ByStatus = ComplaintRepository.CountByStatus(),
                    ByCategory = ComplaintRepository.CountByCategory(),
                    Total = ComplaintRepository.CountAll(),
                    AverageDays = ComplaintRepository.AverageResolutionDays(),
                    TopCategory = ComplaintRepository.MostFrequentCategory()
                });

                if (version != _loadVersion || IsDisposed)
                    return;

                _recentSource.DataSource = data.Recent;
                _statusCounts = data.ByStatus;
                _categoryCounts = data.ByCategory;
                UpdateSummaryCards(data.Total);

                _lblInsights.Text =
                    "Avg. resolution time: " + (data.AverageDays.HasValue ? data.AverageDays.Value.ToString("0.0") + " days" : "n/a") +
                    "   |   Most frequent category: " + (data.TopCategory ?? "n/a");
            }
            catch (SqlException ex)
            {
                _lblInsights.Text = "Statistics could not be loaded.";
                DbErrors.Show(this, "The dashboard data could not be loaded.", ex);
                return;
            }

            pnlChartStatus.Invalidate();
            pnlChartCategory.Invalidate();
        }

        private void SetupToolButtons()
        {
            StyleSidebarButton(_btnReports, "Reports && Import", 263);
            StyleSidebarButton(_btnLiveServer, "Live Server (TCP)", 319);
            _btnReports.Click += (s, e) => ShowReports();
            _btnLiveServer.Click += (s, e) => ShowLiveServer();

            _lblServerState.BackColor = Color.Transparent;
            _lblServerState.ForeColor = Color.FromArgb(203, 213, 225);
            _lblServerState.Font = new Font("Segoe UI", 8.5F);
            _lblServerState.Location = new Point(20, 365);
            _lblServerState.Size = new Size(180, 40);
            pnlSidebar.Controls.Add(_lblServerState);

            ComplaintServer.Instance.RunningChanged += ServerStateChanged;
            ComplaintServer.Instance.ClientsChanged += ServerClientsChanged;
            FormClosed += (s, e) =>
            {
                ComplaintServer.Instance.RunningChanged -= ServerStateChanged;
                ComplaintServer.Instance.ClientsChanged -= ServerClientsChanged;
            };
            UpdateServerLabel();
        }

        private void StyleSidebarButton(Button button, string text, int top)
        {
            button.BackColor = btnManageComplaints.BackColor;
            button.Cursor = Cursors.Hand;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(190, 198, 230);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 52, 140);
            button.Font = new Font("Segoe UI", 10F);
            button.ForeColor = Color.White;
            button.Location = new Point(20, top);
            button.Size = new Size(180, 40);
            button.Text = text;
            button.UseVisualStyleBackColor = false;
            pnlSidebar.Controls.Add(button);
        }

        private void ServerStateChanged(bool running)
        {
            ShowServerState();
        }

        private void ServerClientsChanged()
        {
            ShowServerState();
        }

        private void ShowServerState()
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowServerState));
                return;
            }

            UpdateServerLabel();
        }

        private void UpdateServerLabel()
        {
            ComplaintServer server = ComplaintServer.Instance;
            _lblServerState.Text = server.IsRunning
                ? "Server: running on port " + server.Port + Environment.NewLine + server.GetClients().Count + " client(s) connected"
                : "Server: stopped";
        }

        private void ShowReports()
        {
            if (_reportForm == null || _reportForm.IsDisposed)
                _reportForm = new ReportCenterForm();

            _reportForm.Show();
            _reportForm.Activate();
        }

        private void ShowLiveServer()
        {
            if (_serverForm == null || _serverForm.IsDisposed)
                _serverForm = new ServerForm();

            _serverForm.Show();
            _serverForm.Activate();
        }

        public void CloseToolWindows()
        {
            if (_reportForm != null && !_reportForm.IsDisposed)
                _reportForm.Close();

            if (_serverForm != null && !_serverForm.IsDisposed)
                _serverForm.CloseAndStop();
            else if (ComplaintServer.Instance.IsRunning)
                _ = ComplaintServer.Instance.StopAsync();
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>
        /// Connects all custom drawing on this screen:
        /// donut + bar charts, colored badges in the table, flicker-free redraws and Ctrl+P print preview.
        /// </summary>
        private void SetupGraphics()
        {
            GdiHelpers.EnableDoubleBuffering(pnlSidebar);
            GdiHelpers.EnableDoubleBuffering(pnlChartStatus);
            GdiHelpers.EnableDoubleBuffering(pnlChartCategory);

            pnlChartStatus.Paint += pnlChartStatus_Paint;
            pnlChartCategory.Paint += pnlChartCategory_Paint;
            GdiHelpers.RedrawOnResize(pnlChartStatus);
            GdiHelpers.RedrawOnResize(pnlChartCategory);

            // Status and Priority cells become colored pills (the cell text is unchanged)
            GdiHelpers.AttachBadges(dgvRecent, colRecentStatus.Name, GdiHelpers.StatusColor);
            GdiHelpers.AttachBadges(dgvRecent, colRecentPriority.Name, GdiHelpers.PriorityColor);

            // Ctrl+P = print preview of the dashboard report
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.P)
                {
                    e.SuppressKeyPress = true;
                    PrintReport();
                }
            };
        }

        /// <summary>
        /// Fills the 4 summary cards from the database counts.
        /// Open = New + Under Review, Resolved = Resolved + Closed.
        /// </summary>
        private void UpdateSummaryCards(int total)
        {
            var byStatus = _statusCounts.ToDictionary(k => k.Key, k => k.Value);
            int Get(string s) => byStatus.TryGetValue(s, out int n) ? n : 0;

            lblValTotal.Text = total.ToString();
            lblValOpen.Text = (Get("New") + Get("Under Review")).ToString();
            lblValInProgress.Text = Get("In Progress").ToString();
            lblValResolved.Text = (Get("Resolved") + Get("Closed")).ToString();
        }

        /// <summary>Donut chart: complaints by status (slice colors match the status badges).</summary>
        private void pnlChartStatus_Paint(object? sender, PaintEventArgs e)
        {
            using var font = new Font("Segoe UI", 9F);
            GdiHelpers.DrawDonutChart(e.Graphics, pnlChartStatus.ClientRectangle,
                _statusCounts, (label, i) => GdiHelpers.StatusColor(label), font);
        }

        /// <summary>Horizontal bar chart: complaints by category, largest first.</summary>
        private void pnlChartCategory_Paint(object? sender, PaintEventArgs e)
        {
            using var font = new Font("Segoe UI", 9F);
            GdiHelpers.DrawBarChart(e.Graphics, pnlChartCategory.ClientRectangle, _categoryCounts, font);
        }

        /// <summary>Print preview: both charts on top, then the Recent Complaints table.</summary>
        private void PrintReport()
        {
            GdiHelpers.ShowPrintPreview(this, "Admin Dashboard - Complaints Report", dgvRecent, (g, area) =>
            {
                using var font = new Font("Segoe UI", 9F);
                var left = new Rectangle(area.X, area.Y, area.Width / 2 - 10, area.Height);
                var right = new Rectangle(area.X + area.Width / 2 + 10, area.Y, area.Width / 2 - 10, area.Height);
                GdiHelpers.DrawDonutChart(g, left, _statusCounts, (label, i) => GdiHelpers.StatusColor(label), font);
                GdiHelpers.DrawBarChart(g, right, _categoryCounts, font);
            }, 220);
        }

        /// <summary>
        /// Paints the sidebar with a navy-to-blue gradient.
        /// </summary>
        private void pnlSidebar_Paint(object sender, PaintEventArgs e)
        {
            var rect = pnlSidebar.ClientRectangle;
            if (rect.Width == 0 || rect.Height == 0) return;

            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                rect,
                Color.FromArgb(14, 18, 62),
                Color.FromArgb(42, 66, 180),
                System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillRectangle(brush, rect);
        }

        private void pnlSidebar_Resize(object sender, EventArgs e)
        {
            pnlSidebar.Invalidate();
        }

        private void btnAdminDashboard_Click(object sender, EventArgs e)
        {
            Show();
            Activate();
        }

        private void btnManageComplaints_Click(object sender, EventArgs e)
        {
            if (_manageComplaintsForm == null || _manageComplaintsForm.IsDisposed)
                _manageComplaintsForm = new ManageComplaintsForm(_loginForm, this);

            Hide();
            _manageComplaintsForm.Show();
            _manageComplaintsForm.Activate();
        }

        public void HideManageComplaints()
        {
            if (_manageComplaintsForm != null && !_manageComplaintsForm.IsDisposed)
                _manageComplaintsForm.Hide();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            _loginForm.ReturnToLogin();
        }
    }
}
