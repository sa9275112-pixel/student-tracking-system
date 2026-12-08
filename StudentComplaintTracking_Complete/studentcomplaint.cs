using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Student_Dashboard;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;
namespace WinFormsApp1
{
    public partial class LoginForm : Form
    {
        private StudentDashboard? _studentDashboard;
        private AdminLoginForm? _adminLoginForm;
        private StudentComplaintTracking.Forms.AdminDashboardForm? _adminDashboardForm;
        public LoginForm()
        {
            InitializeComponent();
            SetupGraphics();
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>
        /// Gradient header, soft shadow around the login card and an underline
        /// under the selected role (Student).
        /// </summary>
        private void SetupGraphics()
        {
            GdiHelpers.EnableDoubleBuffering(this);
            GdiHelpers.EnableDoubleBuffering(headerPanel);

            // Header text must be see-through so the gradient shows behind it
            label1.BackColor = Color.Transparent;
            headerPanel.Paint += (s, e) =>
                GdiHelpers.FillGradient(e.Graphics, headerPanel.ClientRectangle, System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            GdiHelpers.RedrawOnResize(headerPanel);

            Paint += (s, e) => GdiHelpers.DrawShadow(e.Graphics, loginPanel.Bounds, 8, 4);
            Resize += (s, e) => Invalidate();

            loginPanel.Paint += loginPanel_Paint;
            btnStudent.Click += (s, e) => loginPanel.Invalidate();
        }

        /// <summary>Rounded accent bar under the Student role button.</summary>
        private void loginPanel_Paint(object? sender, PaintEventArgs e)
        {
            GdiHelpers.HighQuality(e.Graphics);
            var bar = new Rectangle(btnStudent.Left + 20, btnStudent.Bottom + 3, btnStudent.Width - 40, 4);
            GdiHelpers.FillRounded(e.Graphics, bar, 2, GdiHelpers.Blue);
        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
        }
        private void btnAdmin_Click(object sender, EventArgs e)
        {
            if (_adminLoginForm == null || _adminLoginForm.IsDisposed)
                _adminLoginForm = new AdminLoginForm(this);

            _adminLoginForm.Show();
            _adminLoginForm.Activate();
            this.Hide();
        }

        public void ShowAdminDashboard()
        {
            if (_adminDashboardForm == null || _adminDashboardForm.IsDisposed)
                _adminDashboardForm = new StudentComplaintTracking.Forms.AdminDashboardForm(this);

            _adminDashboardForm.Show();
            _adminDashboardForm.Activate();
            this.Hide();
        }

        public void ReturnToLogin()
        {
            Session.SignOutAdmin();

            if (_adminLoginForm != null && !_adminLoginForm.IsDisposed)
                _adminLoginForm.Hide();
            if (_adminDashboardForm != null && !_adminDashboardForm.IsDisposed)
            {
                _adminDashboardForm.HideManageComplaints();
                _adminDashboardForm.CloseToolWindows();
                _adminDashboardForm.Hide();
            }

            Show();
            Activate();
        }

        private void btnStudent_Click(object sender, EventArgs e)
        {
            // Select Student as the active login role.
            btnStudent.BackColor = Color.Navy;
            btnStudent.ForeColor = Color.LightGray;
            btnAdmin.BackColor = Color.LightGray;
            btnAdmin.ForeColor = Color.Navy;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string studentId = textBox1.Text.Trim();
            string password = txtPassword.Text;

            // 1) Input validation (before touching the database)
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Please enter your Student ID and password.",
                    "Missing information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!Regex.IsMatch(studentId, "^[A-Za-z0-9]{1,20}$"))
            {
                MessageBox.Show(
                    "The Student ID can contain only letters and digits (up to 20 characters), for example S1001.",
                    "Invalid Student ID",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            // 2) Check the credentials in the Students table
            UserInfo? student;
            try
            {
                student = AuthService.ValidateStudent(studentId, password);
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The login could not be checked.", ex);
                return;
            }

            if (student == null)
            {
                MessageBox.Show(
                    "The Student ID or the password is incorrect.",
                    "Login failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtPassword.Clear();
                txtPassword.Focus();
                return;
            }

            // 3) Open a fresh dashboard for this student
            Session.SignInStudent(student);
            txtPassword.Clear();

            if (_studentDashboard != null && !_studentDashboard.IsDisposed)
                _studentDashboard.DisposeWithChildren();

            _studentDashboard = new StudentDashboard(this);
            _studentDashboard.Show();
            _studentDashboard.Activate();
            this.Hide();
        }
    }
}

