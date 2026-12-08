using System.Data;
using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;
using StudentComplaintTracking.Network;

namespace StudentComplaintTracking.Forms
{
    /// <summary>
    /// Manage Complaints (admin): search and filter the complaints stored in the database,
    /// select one, change its status / priority / department and save it, or delete it.
    /// </summary>
    public partial class ManageComplaintsForm : Form
    {
        /// <summary>True when the window was closed with the "Admin Dashboard" button.</summary>
        public bool BackToDashboard { get; private set; }

        private readonly WinFormsApp1.LoginForm _loginForm;
        private readonly AdminDashboardForm _adminDashboardForm;

        /// <summary>Data binding: the grid shows this BindingSource, which wraps the DataTable loaded from the database.</summary>
        private readonly BindingSource _complaintsSource = new BindingSource();

        /// <summary>Department name -> DepartmentId (for the "Assign to" list).</summary>
        private readonly Dictionary<string, int> _departmentIds = new Dictionary<string, int>();

        /// <summary>True while lists are being filled, so their events do not reload the grid again and again.</summary>
        private bool _loading;

        public ManageComplaintsForm(WinFormsApp1.LoginForm loginForm, AdminDashboardForm adminDashboardForm)
        {
            _loginForm = loginForm;
            _adminDashboardForm = adminDashboardForm;
            InitializeComponent();

            txtSearch.MaxLength = 40;
            txtResponse.MaxLength = 500;

            SetupGrid();
            LoadLookups();
            ResetFilters();
            cboNewStatus.SelectedIndex = 0;
            cboAssignTo.SelectedIndex = 0;
            cboNewPriority.SelectedIndex = 1; // Medium

            // Search / filter / update / delete
            btnSearch.Click += (s, e) => LoadComplaints();
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadComplaints();
                }
            };
            cboStatus.SelectedIndexChanged += FilterChanged;
            cboCategory.SelectedIndexChanged += FilterChanged;
            cboPriority.SelectedIndexChanged += FilterChanged;
            btnSaveChanges.Click += btnSaveChanges_Click;
            btnDeleteComplaint.Click += btnDeleteComplaint_Click;

            SetupGraphics();

            // Reload every time the screen becomes visible, so the list always shows the latest database state.
            VisibleChanged += (s, e) => { if (Visible) LoadComplaints(); };
        }

        // ───────────── Database: loading, search and filters ─────────────

        /// <summary>Connects the grid columns to the fields of the DataTable (data binding).</summary>
        private void SetupGrid()
        {
            dgvComplaints.AutoGenerateColumns = false;
            colId.DataPropertyName = "Code";
            colTitle.DataPropertyName = "Title";
            colStudent.DataPropertyName = "StudentName";
            colCategory.DataPropertyName = "Category";
            colStatus.DataPropertyName = "Status";
            colPriority.DataPropertyName = "Priority";
            colAssignedTo.DataPropertyName = "AssignedTo";
            colSubmitted.DataPropertyName = "SubmittedAt";
            colSubmitted.DefaultCellStyle.Format = "dd/MM/yyyy";
            dgvComplaints.DataSource = _complaintsSource;
        }

        /// <summary>Fills the Category filter and the "Assign to" list from the database.</summary>
        private void LoadLookups()
        {
            _loading = true;

            // The first entries never depend on the database
            cboCategory.Items.Clear();
            cboCategory.Items.Add("All");
            cboAssignTo.Items.Clear();
            cboAssignTo.Items.Add("Unassigned");
            _departmentIds.Clear();

            try
            {
                foreach (DataRow row in ComplaintRepository.GetCategories().Rows)
                    cboCategory.Items.Add(row["Name"].ToString() ?? "");

                foreach (DataRow row in ComplaintRepository.GetDepartments().Rows)
                {
                    string name = row["Name"].ToString() ?? "";
                    _departmentIds[name] = Convert.ToInt32(row["DepartmentId"]);
                    cboAssignTo.Items.Add(name);
                }
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The category and department lists could not be loaded.", ex);
            }
            finally
            {
                _loading = false;
            }
        }

        private void FilterChanged(object? sender, EventArgs e)
        {
            if (!_loading)
                LoadComplaints();
        }

        /// <summary>The selected value of a filter list, or null when "All" is selected.</summary>
        private static string? FilterValue(ComboBox box) =>
            box.SelectedIndex <= 0 ? null : box.SelectedItem?.ToString();

        /// <summary>
        /// Reads the complaints that match the search text and filters from the database into a DataTable,
        /// binds it to the grid and keeps the same complaint selected (when it is still in the list).
        /// </summary>
        private void LoadComplaints(int? keepSelectedId = null)
        {
            int? selectedId = keepSelectedId ?? SelectedComplaintId();

            DataTable complaints;
            try
            {
                complaints = ComplaintRepository.Search(
                    txtSearch.Text,
                    FilterValue(cboStatus),
                    FilterValue(cboCategory),
                    FilterValue(cboPriority));
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The complaints could not be loaded.", ex);
                return;
            }

            _complaintsSource.DataSource = complaints;
            lblCount.Text = complaints.Rows.Count + (complaints.Rows.Count == 1 ? " complaint" : " complaints");
            SelectRow(selectedId);
        }

        /// <summary>ComplaintId (primary key) of the selected grid row, or null when nothing is selected.</summary>
        private int? SelectedComplaintId()
        {
            if (dgvComplaints.CurrentRow?.DataBoundItem is DataRowView view)
                return Convert.ToInt32(view["ComplaintId"]);
            return null;
        }

        private void SelectRow(int? complaintId)
        {
            if (complaintId == null)
                return;

            foreach (DataGridViewRow row in dgvComplaints.Rows)
            {
                if (row.DataBoundItem is DataRowView view && Convert.ToInt32(view["ComplaintId"]) == complaintId)
                {
                    dgvComplaints.CurrentCell = row.Cells[colId.Index];
                    row.Selected = true;
                    return;
                }
            }
        }

        // ───────────── Database: update and delete ─────────────

        private async void btnSaveChanges_Click(object? sender, EventArgs e)
        {
            int? complaintId = SelectedComplaintId();
            if (complaintId == null)
            {
                Warn("Please select a complaint from the list first.");
                return;
            }

            string? status = cboNewStatus.SelectedItem?.ToString();
            string? priority = cboNewPriority.SelectedItem?.ToString();
            string? department = cboAssignTo.SelectedItem?.ToString();
            string response = txtResponse.Text.Trim();

            // Input validation
            if (status == null || priority == null || department == null)
            {
                Warn("Please choose a status, a priority and who the complaint is assigned to.");
                return;
            }

            if (response.Length > 500)
            {
                Warn("The response can be at most 500 characters.");
                return;
            }

            if ((status == "Resolved" || status == "Rejected") && response.Length == 0)
            {
                Warn("Please write a response to the student before setting the status to " + status + ".");
                txtResponse.Focus();
                return;
            }

            // The student can only be notified when there is a response to show
            bool notifyStudent = chkNotify.Checked && response.Length > 0;

            int? departmentId = null;
            if (department != "Unassigned")
            {
                if (!_departmentIds.TryGetValue(department, out int id))
                {
                    Warn("The selected department was not found. Please reload the screen.");
                    return;
                }
                departmentId = id;
            }

            try
            {
                int rows = ComplaintRepository.Update(complaintId.Value, status, priority, departmentId,
                    response, notifyStudent, Session.AdminName ?? "Admin");

                string liveNote = await SendLiveNotificationAsync(complaintId.Value, status, notifyStudent ? response : "");

                MessageBox.Show(
                    rows + " complaint updated." + (notifyStudent ? " The student will see your response." : "") + liveNote,
                    "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadComplaints(complaintId); // refresh the grid with the new database values
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                DbErrors.Show(this, "The changes could not be saved. Nothing was changed.", ex);
                LoadComplaints(complaintId);
            }
        }

        private void btnDeleteComplaint_Click(object? sender, EventArgs e)
        {
            int? complaintId = SelectedComplaintId();
            if (complaintId == null)
            {
                Warn("Please select a complaint from the list first.");
                return;
            }

            DialogResult answer = MessageBox.Show(
                "Delete complaint " + lblSelected.Text + "?" + Environment.NewLine + Environment.NewLine +
                "Its history is deleted too. This cannot be undone.",
                "Confirm delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
                return;

            try
            {
                int rows = ComplaintRepository.Delete(complaintId.Value);

                MessageBox.Show(
                    rows == 1 ? "The complaint was deleted." : "The complaint was already deleted.",
                    "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadComplaints(); // refresh the grid
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The complaint could not be deleted. Nothing was changed.", ex);
            }
        }

        private async Task<string> SendLiveNotificationAsync(int complaintId, string status, string response)
        {
            if (!ComplaintServer.Instance.IsRunning)
                return "";

            try
            {
                var owner = await ComplaintQueries.GetComplaintOwnerAsync(complaintId);
                if (owner == null)
                    return "";

                string text = "Your complaint " + owner.Value.Code + " \"" + owner.Value.Title + "\" is now " + status + "." +
                              (response != "" ? " Response: " + response : "");
                int delivered = await ComplaintServer.Instance.NotifyStudentAsync(owner.Value.StudentId, text);

                return delivered > 0
                    ? Environment.NewLine + "A live notification was sent to the student's open app."
                    : Environment.NewLine + "The student is not connected to the live server right now.";
            }
            catch (SqlException ex)
            {
                return Environment.NewLine + "The live notification could not be prepared: " + DbErrors.Describe(ex);
            }
        }

        private void Warn(string message)
        {
            MessageBox.Show(message, "Check your input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>
        /// Colored Status / Priority badges in the table, a status-colored marker next to
        /// the selected complaint, flicker-free redraws and Ctrl+P print preview.
        /// </summary>
        private void SetupGraphics()
        {
            GdiHelpers.EnableDoubleBuffering(pnlSidebar);
            GdiHelpers.EnableDoubleBuffering(pnlUpdate);

            GdiHelpers.AttachBadges(dgvComplaints, colStatus.Name, GdiHelpers.StatusColor);
            GdiHelpers.AttachBadges(dgvComplaints, colPriority.Name, GdiHelpers.PriorityColor);

            pnlUpdate.Paint += pnlUpdate_Paint;
            dgvComplaints.SelectionChanged += (s, e) => pnlUpdate.Invalidate();

            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.P)
                {
                    e.SuppressKeyPress = true;
                    GdiHelpers.ShowPrintPreview(this, "All Complaints", dgvComplaints);
                }
            };
        }

        /// <summary>
        /// Draws a rounded bar in the selected complaint's status color,
        /// just left of the "Selected complaint" text.
        /// </summary>
        private void pnlUpdate_Paint(object? sender, PaintEventArgs e)
        {
            var row = dgvComplaints.CurrentRow;
            if (row == null) return;

            string status = row.Cells[colStatus.Index].Value?.ToString() ?? "";
            var bar = new Rectangle(lblSelected.Left - 9, lblSelected.Top, 5, lblSelected.Height);
            GdiHelpers.HighQuality(e.Graphics);
            GdiHelpers.FillRounded(e.Graphics, bar, 2, GdiHelpers.StatusColor(status));
        }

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

        private void pnlSidebar_Resize(object sender, EventArgs e) => pnlSidebar.Invalidate();

        private void btnAdminDashboard_Click(object sender, EventArgs e)
        {
            Hide();
            _adminDashboardForm.Show();
            _adminDashboardForm.Activate();
        }

        private void btnManageComplaints_Click(object sender, EventArgs e)
        {
            Show();
            Activate();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Hide();
            _loginForm.ReturnToLogin();
        }

        private void ResetFilters()
        {
            _loading = true;
            txtSearch.Clear();
            cboStatus.SelectedIndex = 0;
            cboCategory.SelectedIndex = 0;
            cboPriority.SelectedIndex = 0;
            _loading = false;
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ResetFilters();
            LoadComplaints();
        }

        /// <summary>
        /// Select Record -> Load Values into Controls: shows the selected complaint in the Update panel
        /// and puts its current status, priority and department into the lists, ready for editing.
        /// </summary>
        private void dgvComplaints_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvComplaints.CurrentRow == null || dgvComplaints.CurrentRow.DataBoundItem is not DataRowView view)
            {
                lblSelected.Text = "-";
                return;
            }

            var row = dgvComplaints.CurrentRow;
            lblSelected.Text = row.Cells[colId.Index].Value + " - " + row.Cells[colTitle.Index].Value;

            cboNewStatus.SelectedItem = view["Status"].ToString();
            cboNewPriority.SelectedItem = view["Priority"].ToString();
            cboAssignTo.SelectedItem = view["AssignedTo"].ToString();
            txtResponse.Clear();
        }
    }
}
