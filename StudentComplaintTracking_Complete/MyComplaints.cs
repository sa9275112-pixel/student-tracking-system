using System;
using System.Data;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Data.SqlClient;
using Student_Dashboard;
using StudentComplaints;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;

namespace StudentComplaintTracking.Forms
{
    public partial class MyComplaints : Form
    {
        private readonly StudentDashboard _dashboardForm;
        private readonly SubmitComplaintForm _submitComplaintForm;
        private readonly Form? _loginForm;

        /// <summary>Scrollable area that holds one card per complaint of the logged-in student.</summary>
        private Panel _cardsHost = null!;

        public MyComplaints(StudentDashboard dashboardForm, SubmitComplaintForm submitComplaintForm, Form? loginForm)
        {
            _dashboardForm = dashboardForm;
            _submitComplaintForm = submitComplaintForm;
            _loginForm = loginForm;

            InitializeComponent();
            BuildCardsHost();
            AddStatusGuideSection();

            // Connect the existing sidebar buttons without changing their design.
            button1.Click += (sender, e) => _dashboardForm.ShowDashboard();
            button2.Click += (sender, e) => _dashboardForm.ShowSubmitComplaint();
            button4.Click += (sender, e) => _dashboardForm.LogoutToLogin();

            SetupGraphics();

            // Reload every time this screen becomes visible, so new complaints and admin updates show up.
            VisibleChanged += (s, e) => { if (Visible) LoadComplaints(); };
        }

        // ───────────── Database ─────────────

        /// <summary>
        /// The designer's two fixed sample cards are replaced by a scrollable area;
        /// the real cards are generated from the Complaints table.
        /// </summary>
        private void BuildCardsHost()
        {
            Controls.Remove(pnlComplaint1);
            Controls.Remove(panel1);
            pnlComplaint1.Dispose();
            panel1.Dispose();

            _cardsHost = new Panel
            {
                Name = "pnlCards",
                Location = new Point(260, 95),
                Size = new Size(794, 385),
                AutoScroll = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(_cardsHost);
        }

        /// <summary>Loads the logged-in student's complaints from the database and builds one card for each.</summary>
        private void LoadComplaints()
        {
            string? studentId = Session.StudentId;
            if (studentId == null)
                return;

            DataTable complaints;
            try
            {
                complaints = ComplaintRepository.GetForStudent(studentId);
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "Your complaints could not be loaded.", ex);
                return;
            }

            _cardsHost.SuspendLayout();

            foreach (Control old in _cardsHost.Controls.Cast<Control>().ToList())
            {
                _cardsHost.Controls.Remove(old);
                old.Dispose();
            }

            if (complaints.Rows.Count == 0)
            {
                _cardsHost.Controls.Add(new Label
                {
                    AutoSize = false,
                    Location = new Point(0, 10),
                    Size = new Size(740, 40),
                    Font = new Font("Segoe UI", 11F),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Text = "You have not submitted any complaints yet. Use \"Submit Complaints\" to send your first one."
                });
            }

            int index = 0;
            foreach (DataRow row in complaints.Rows)
            {
                _cardsHost.Controls.Add(CreateCard(row, index));
                index++;
            }

            _cardsHost.ResumeLayout();
        }

        /// <summary>Builds one complaint card (same look as the original design) from a database row.</summary>
        private static Panel CreateCard(DataRow row, int index)
        {
            string code = row["Code"].ToString() ?? "";
            string title = row["Title"].ToString() ?? "";
            string category = row["Category"].ToString() ?? "";
            string status = row["Status"].ToString() ?? "";
            string priority = row["Priority"].ToString() ?? "";
            string description = (row["Description"].ToString() ?? "").Replace("\r", " ").Replace("\n", " ");
            DateTime submitted = Convert.ToDateTime(row["SubmittedAt"]);
            string? response = row["LastResponse"] as string; // NULL when the admin has not written to the student

            var card = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Location = new Point(0, index * 190),
                Size = new Size(770, 180)
            };

            card.Controls.Add(MakeLabel(title, 12, 10, 610, 38, new Font("Segoe UI", 16F, FontStyle.Bold), Color.MidnightBlue));
            card.Controls.Add(MakeLabel("Complaint ID: " + code, 25, 56, 250, 22, new Font("Segoe UI", 9F, FontStyle.Bold), Color.Black));
            card.Controls.Add(MakeLabel("Category: " + category, 25, 80, 250, 22, new Font("Segoe UI", 9F, FontStyle.Bold), Color.Black));
            card.Controls.Add(MakeLabel("Submitted: " + submitted.ToString("dd/MM/yyyy"), 25, 104, 250, 22, new Font("Segoe UI", 9F, FontStyle.Bold), Color.Black));
            card.Controls.Add(MakeLabel("Description", 25, 128, 200, 22, new Font("Segoe UI", 9F, FontStyle.Bold), Color.Black));
            card.Controls.Add(MakeLabel(description, 25, 151, 725, 22, new Font("Segoe UI", 9F), Color.FromArgb(55, 55, 55)));

            if (!string.IsNullOrWhiteSpace(response))
            {
                card.Controls.Add(MakeLabel("Response: " + response.Replace("\r", " ").Replace("\n", " "),
                    300, 122, 450, 24, new Font("Segoe UI", 8.5F, FontStyle.Italic), Color.FromArgb(30, 64, 175)));
            }

            GdiHelpers.EnableDoubleBuffering(card);
            card.Paint += (s, e) => PaintComplaintCard(e.Graphics, card, status, priority);
            return card;
        }

        private static Label MakeLabel(string text, int x, int y, int width, int height, Font font, Color color)
        {
            return new Label
            {
                AutoSize = false,
                AutoEllipsis = true,
                Location = new Point(x, y),
                Size = new Size(width, height),
                Font = font,
                ForeColor = color,
                Text = text
            };
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>Follow-up steps shown on every complaint card.</summary>
        private static readonly string[] TrackerSteps = { "Submitted", "Pending", "In Progress", "Resolved" };

        /// <summary>Sidebar gradient and flicker-free drawing of the card area.</summary>
        private void SetupGraphics()
        {
            GdiHelpers.AttachSidebarGradient(pnlSidebar);
            GdiHelpers.EnableDoubleBuffering(_cardsHost);
        }

        /// <summary>Position of a status in the tracker, or -1 when it has no place there (Rejected).</summary>
        private static int StepIndex(string status)
        {
            switch (status)
            {
                case "New": return 0;
                case "Under Review": return 1;
                case "In Progress": return 2;
                case "Resolved":
                case "Closed": return 3;
                default: return -1;
            }
        }

        /// <summary>
        /// Draws a colored strip on the card's left edge, the priority badge in the top-right corner and the
        /// status tracker (Submitted → Pending → In Progress → Resolved) in the free space on the right.
        /// </summary>
        private static void PaintComplaintCard(Graphics g, Panel card, string status, string priority)
        {
            GdiHelpers.HighQuality(g);
            var color = GdiHelpers.StatusColor(status);

            using (var strip = new SolidBrush(color))
                g.FillRectangle(strip, 0, 0, 6, card.ClientSize.Height);

            using var font = new Font("Segoe UI", 8.5F);

            int current = StepIndex(status);
            if (current >= 0)
            {
                GdiHelpers.DrawStatusTracker(g, new Rectangle(300, 58, 460, 60), TrackerSteps, current, font);
            }
            else
            {
                // Rejected complaints do not move along the tracker: show the status itself
                using var statusFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                GdiHelpers.DrawBadge(g, new Rectangle(300, 66, 150, 34), status, color, statusFont);
            }

            using var badgeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            GdiHelpers.DrawBadge(g, new Rectangle(card.ClientSize.Width - 160, 12, 150, 30),
                priority + " priority", GdiHelpers.PriorityColor(priority), badgeFont);
        }

        private void AddStatusGuideSection()
        {
            var guidePanel = new Panel
            {
                Name = "pnlStatusGuide",
                Location = new Point(260, 485),
                Size = new Size(794, 145),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var heading = new Label
            {
                Text = "Complaint Status & Follow-up Guide",
                Location = new Point(15, 8),
                Size = new Size(750, 30),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.MidnightBlue
            };
            guidePanel.Controls.Add(heading);

            AddGuideItem(guidePanel, "Pending", "Your complaint has been received and is waiting for review.", 15, 43, 365);
            AddGuideItem(guidePanel, "In Progress", "The administration is currently reviewing your complaint.", 15, 76, 365);
            AddGuideItem(guidePanel, "Resolved", "The issue has been reviewed and addressed.", 15, 109, 365);
            AddGuideItem(guidePanel, "Follow-up", "Check this page regularly for status updates and replies.", 395, 43, 380);
            AddGuideItem(guidePanel, "Need Help?", "Contact Student Affairs if your complaint is delayed.", 395, 89, 380);

            Controls.Add(guidePanel);
            guidePanel.BringToFront();
        }

        private static void AddGuideItem(Panel parent, string title, string description, int x, int y, int width)
        {
            var item = new Label
            {
                Text = title + ": " + description,
                Location = new Point(x, y),
                Size = new Size(width, 36),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(55, 55, 55),
                AutoSize = false
            };
            parent.Controls.Add(item);
        }

        // Event handlers that the Designer file still connects (the sample cards were replaced by database cards)
        private void label1_Click(object sender, EventArgs e) { }
        private void lblWelcome_Click(object sender, EventArgs e) { }
        private void lblTitle_Click(object sender, EventArgs e) { }
        private void lblSubmit_Click(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
        private void label3_Click(object sender, EventArgs e) { }
        private void label6_Click(object sender, EventArgs e) { }
    }
}
