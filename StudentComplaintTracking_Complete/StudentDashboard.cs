using System.Data;
using Microsoft.Data.SqlClient;
using StudentComplaints;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Forms;
using StudentComplaintTracking.Gdi;
using StudentComplaintTracking.Network;
namespace Student_Dashboard
{
    public partial class StudentDashboard : Form
    {
        private readonly Form? _loginForm;
        private SubmitComplaintForm? _submitComplaintForm;
        private MyComplaints? _myComplaintsForm;
        private ClientForm? _liveSupportForm;
        private readonly Button _btnLiveSupport = new Button();

        /// <summary>Data binding: the grid shows this BindingSource, which wraps the DataTable loaded from the database.</summary>
        private readonly BindingSource _recentSource = new BindingSource();

        // Numbers shown in the cards and the progress ring (calculated from the database)
        private int _totalCount;
        private int _resolvedCount;

        public StudentDashboard(Form? loginForm = null)
        {
            _loginForm = loginForm;
            InitializeComponent();
            btnMyComplaints.Click += btnMyComplaints_Click;
            AddDashboardSections();
            AddLiveSupportButton();

            lblWelcome.Text = "Welcome Back, " + (Session.StudentName ?? "Student") + "!";

            // Bind the grid to the database data
            dgvRecentComplaints.AutoGenerateColumns = false;
            ComplaintID.DataPropertyName = "Code";
            Title.DataPropertyName = "Title";
            Category.DataPropertyName = "Category";
            Date.DataPropertyName = "SubmittedAt";
            Date.DefaultCellStyle.Format = "dd/MM/yyyy";
            Status.DataPropertyName = "Status";
            dgvRecentComplaints.DataSource = _recentSource;

            // Reload every time the dashboard becomes visible, so a complaint that was just
            // submitted (or updated by an admin) is shown immediately.
            VisibleChanged += (s, e) => { if (Visible) LoadData(); };

            SetupGraphics();
        }

        /// <summary>Loads this student's recent complaints and the three summary numbers from the database.</summary>
        private void LoadData()
        {
            string? studentId = Session.StudentId;
            if (studentId == null)
                return;

            try
            {
                _recentSource.DataSource = ComplaintRepository.GetForStudent(studentId, 5);

                var byStatus = ComplaintRepository.CountByStatus(studentId).ToDictionary(k => k.Key, k => k.Value);
                int Get(string status) => byStatus.TryGetValue(status, out int n) ? n : 0;

                _totalCount = byStatus.Values.Sum();
                _resolvedCount = Get("Resolved");

                label1.Text = _resolvedCount.ToString();                                   // Resolved
                label2.Text = (Get("New") + Get("Under Review") + Get("In Progress")).ToString(); // Pending
                label3.Text = _totalCount.ToString();                                      // Total

                pnlMainContent.Invalidate(RingBounds());
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "Your complaints could not be loaded.", ex);
            }
        }

        private void AddLiveSupportButton()
        {
            _btnLiveSupport.BackColor = Color.DarkSlateBlue;
            _btnLiveSupport.Cursor = Cursors.Hand;
            _btnLiveSupport.FlatStyle = FlatStyle.Flat;
            _btnLiveSupport.Font = new Font("Segoe UI", 10F);
            _btnLiveSupport.ForeColor = Color.White;
            _btnLiveSupport.Location = new Point(20, 290);
            _btnLiveSupport.Size = new Size(179, 40);
            _btnLiveSupport.Text = "Live Support";
            _btnLiveSupport.UseVisualStyleBackColor = false;
            _btnLiveSupport.Click += (s, e) => ShowLiveSupport();
            pnlSidebar.Controls.Add(_btnLiveSupport);
        }

        public void ShowLiveSupport()
        {
            if (_liveSupportForm == null || _liveSupportForm.IsDisposed)
                _liveSupportForm = new ClientForm(Session.StudentId);

            _liveSupportForm.Show();
            _liveSupportForm.Activate();
        }

        private void CloseLiveSupport()
        {
            if (_liveSupportForm != null && !_liveSupportForm.IsDisposed)
                _liveSupportForm.CloseForLogout();
        }

        /// <summary>Closes this dashboard together with the screens it opened (used when another user logs in).</summary>
        public void DisposeWithChildren()
        {
            CloseLiveSupport();
            if (_submitComplaintForm != null && !_submitComplaintForm.IsDisposed)
                _submitComplaintForm.Dispose();
            if (_myComplaintsForm != null && !_myComplaintsForm.IsDisposed)
                _myComplaintsForm.Dispose();
            Dispose();
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>
        /// Card icons and color accents, a "% resolved" progress ring,
        /// colored status badges in the table and flicker-free redraws.
        /// The sidebar gradient is drawn in panel1_Paint (already connected to pnlSidebar).
        /// </summary>
        private void SetupGraphics()
        {
            GdiHelpers.EnableDoubleBuffering(pnlSidebar);
            GdiHelpers.EnableDoubleBuffering(pnlMainContent);
            GdiHelpers.RedrawOnResize(pnlSidebar);

            // Summary cards: colored top strip + icon (matches the design reference image)
            panel1.Paint += (s, e) => PaintCard(e.Graphics, panel1, GdiHelpers.StatusColor("Resolved"), GdiHelpers.DrawCheckCircleIcon);
            panel2.Paint += (s, e) => PaintCard(e.Graphics, panel2, GdiHelpers.StatusColor("Pending"), GdiHelpers.DrawClockIcon);
            panel3.Paint += (s, e) => PaintCard(e.Graphics, panel3, GdiHelpers.Blue, GdiHelpers.DrawStackIcon);

            GdiHelpers.AttachBadges(dgvRecentComplaints, Status.Name, GdiHelpers.StatusColor);

            pnlMainContent.Paint += pnlMainContent_Paint;
        }

        private delegate void IconPainter(Graphics g, Rectangle r, Color color);

        /// <summary>Colored strip on top of a card and an icon in its bottom-left corner.</summary>
        private static void PaintCard(Graphics g, Panel card, Color color, IconPainter drawIcon)
        {
            GdiHelpers.HighQuality(g);
            using (var strip = new SolidBrush(color))
                g.FillRectangle(strip, 0, 0, card.ClientSize.Width, 4);

            var icon = new Rectangle(10, card.ClientSize.Height - 30, 20, 20);
            drawIcon(g, icon, color);
        }

        /// <summary>Where the progress ring sits: the free space right of the three cards.</summary>
        private Rectangle RingBounds() => new Rectangle(720, 118, 88, 88);

        /// <summary>Progress ring: share of all of the student's complaints that are resolved (from the database).</summary>
        private void pnlMainContent_Paint(object? sender, PaintEventArgs e)
        {
            if (_totalCount == 0) return;

            using var captionFont = new Font("Segoe UI", 8.5F);
            GdiHelpers.DrawProgressRing(e.Graphics, RingBounds(), _resolvedCount / (float)_totalCount,
                GdiHelpers.StatusColor("Resolved"), _resolvedCount + " of " + _totalCount + " resolved", captionFont);
        }


        private void AddDashboardSections()
        {
            // Helpful Information uses the existing empty area below Recent Complaints.
            // The dashboard window and all existing controls remain unchanged.
            var helpfulPanel = CreateSectionPanel(
                "Helpful Information",
                new Point(41, 440),
                new Size(770, 190));

            var helpfulText = new Label
            {
                AutoSize = false,
                Location = new Point(16, 43),
                Size = new Size(735, 132),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(55, 65, 81),
                Text =
                    "• Write a clear title and describe the issue step by step. Include dates, locations, and any relevant details.\n\n" +
                    "• Choose the category that best matches your complaint and attach supporting documents or screenshots when useful.\n\n" +
                    "• Open My Complaints to review your submissions and check their latest status. If you need help or your issue requires urgent attention, contact Student Affairs."
            };
            helpfulPanel.Controls.Add(helpfulText);
            pnlMainContent.Controls.Add(helpfulPanel);
        }

        private static Panel CreateSectionPanel(string title, Point location, Size size)
        {
            var panel = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = location,
                Size = size
            };
            var heading = new Label
            {
                AutoSize = false,
                Location = new Point(12, 10),
                Size = new Size(size.Width - 24, 26),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 45, 90),
                Text = title
            };
            panel.Controls.Add(heading);
            return panel;
        }

        private void btnMyComplaints_Click(object sender, EventArgs e)
        {
            ShowMyComplaints();
        }

        private void StudentDashboard_Load(object sender, EventArgs e)
        {

        }

        // Connected to pnlSidebar in the Designer: paints the sidebar gradient.
        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            if (sender is Control sidebar)
                GdiHelpers.FillGradient(e.Graphics, sidebar.ClientRectangle);
        }

        private void btnNewComplaint_Click(object sender, EventArgs e)
        {
            ShowSubmitComplaint();
        }

        public void ShowSubmitComplaint()
        {
            if (_submitComplaintForm == null || _submitComplaintForm.IsDisposed)
                _submitComplaintForm = new SubmitComplaintForm(this, _loginForm);

            if (_myComplaintsForm != null && !_myComplaintsForm.IsDisposed)
                _myComplaintsForm.Hide();

            Hide();
            _submitComplaintForm.Show();
            _submitComplaintForm.Activate();
        }

        public void ShowMyComplaints()
        {
            if (_submitComplaintForm == null || _submitComplaintForm.IsDisposed)
                _submitComplaintForm = new SubmitComplaintForm(this, _loginForm);

            if (_myComplaintsForm == null || _myComplaintsForm.IsDisposed)
                _myComplaintsForm = new MyComplaints(this, _submitComplaintForm, _loginForm);

            if (_submitComplaintForm != null && !_submitComplaintForm.IsDisposed)
                _submitComplaintForm.Hide();

            Hide();
            _myComplaintsForm.Show();
            _myComplaintsForm.Activate();
        }

        public void ShowDashboard()
        {
            if (_myComplaintsForm != null && !_myComplaintsForm.IsDisposed)
                _myComplaintsForm.Hide();

            if (_submitComplaintForm != null && !_submitComplaintForm.IsDisposed)
                _submitComplaintForm.Hide();

            Show();
            Activate();
        }

        public void LogoutToLogin()
        {
            Session.SignOutStudent();
            CloseLiveSupport();

            if (_myComplaintsForm != null && !_myComplaintsForm.IsDisposed)
                _myComplaintsForm.Hide();

            if (_submitComplaintForm != null && !_submitComplaintForm.IsDisposed)
                _submitComplaintForm.Hide();

            Hide();

            if (_loginForm != null)
            {
                _loginForm.Show();
                _loginForm.Activate();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            LogoutToLogin();
        }

        private void pnlMainContent_Click(object sender, EventArgs e)
        {

        }

        private void pnlMainContent_Click_1(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
private void lblRecentComplaints_Click(object sender, EventArgs e)
        {

        }
    }
}
