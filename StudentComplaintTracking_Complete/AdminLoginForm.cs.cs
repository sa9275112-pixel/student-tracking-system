using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;
using StudentComplaintTracking.Gdi;

namespace WinFormsApp1
{
    public partial class AdminLoginForm : Form
    {
        private readonly LoginForm? mainPage;
        public AdminLoginForm()
        {
            InitializeComponent();
            SetupGraphics();
        }

        // ───────────── GDI+ / Graphics / Visualization ─────────────

        /// <summary>Gradient window background, soft shadow and a gradient accent line on the login card.</summary>
        private void SetupGraphics()
        {
            GdiHelpers.EnableDoubleBuffering(this);

            Paint += (s, e) =>
            {
                GdiHelpers.FillGradient(e.Graphics, ClientRectangle);
                GdiHelpers.DrawShadow(e.Graphics, pnlAdminLogin.Bounds, 8, 5);
            };
            Resize += (s, e) => Invalidate();

            pnlAdminLogin.Paint += (s, e) =>
                GdiHelpers.FillGradient(e.Graphics, new Rectangle(0, 0, pnlAdminLogin.ClientSize.Width, 4),
                                        System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
        }
        public AdminLoginForm(LoginForm previousPage) : this()
        {
            mainPage = previousPage;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void btnAdminLogin_Click(object sender, EventArgs e)
        {
            string username = textBox1.Text.Trim();
            string password = txtAdminPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Please enter your admin username and password.",
                    "Missing information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (username.Length > 50)
            {
                MessageBox.Show(
                    "The username can be at most 50 characters.",
                    "Invalid username",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Check the credentials in the Admins table
            UserInfo? admin;
            try
            {
                admin = AuthService.ValidateAdmin(username, password);
            }
            catch (SqlException ex)
            {
                DbErrors.Show(this, "The login could not be checked.", ex);
                return;
            }

            if (admin == null)
            {
                MessageBox.Show(
                    "The username or the password is incorrect.",
                    "Login failed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtAdminPassword.Clear();
                txtAdminPassword.Focus();
                return;
            }

            if (mainPage == null)
            {
                MessageBox.Show(
                    "The login page is unavailable. Please return to the Login page and try again.",
                    "Navigation error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Session.SignInAdmin(admin);
            txtAdminPassword.Clear();
            mainPage.ShowAdminDashboard();
            Hide();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (mainPage != null)
                mainPage.ReturnToLogin();

            // Keep this form instance available for the next Admin navigation.
            Hide();
        }
    }
}
