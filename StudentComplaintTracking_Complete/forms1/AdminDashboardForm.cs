using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;
using Student_Dashboard;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;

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

            // Reload every time the dashboard becomes visible (for example when coming back
            // from Manage Complaints), so it always shows the latest database state.
            VisibleChanged += (s, e) => { if (Visible) LoadData(); };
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
        private void LoadData()
        {
            try
            {
                _recentSource.DataSource = ComplaintRepository.Search(null, null, null, null, 8);
                _statusCounts = ComplaintRepository.CountByStatus();
                _categoryCounts = ComplaintRepository.CountByCategory();

                int total = ComplaintRepository.CountAll();
                UpdateSummaryCards(total);

                double? averageDays = ComplaintRepository.AverageResolutionDays();
                string? topCategory = ComplaintRepository.MostFrequentCategory();
                _lblInsights.Text =
                    "Avg. resolution time: " + (averageDays.HasValue ? averageDays.Value.ToString("0.0") + " days" : "n/a") +
                    "   |   Most frequent category: " + (topCategory ?? "n/a");
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The dashboard data could not be loaded.", ex);
                return;
            }

            pnlChartStatus.Invalidate();
            pnlChartCategory.Invalidate();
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
