namespace StudentComplaintTracking.Network
{
    partial class ClientForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            pnlHeader = new Panel();
            lblHeader = new Label();
            grpConnection = new GroupBox();
            lblServer = new Label();
            txtServer = new TextBox();
            lblPort = new Label();
            txtPort = new TextBox();
            lblStudent = new Label();
            txtStudentId = new TextBox();
            btnConnect = new Button();
            btnDisconnect = new Button();
            lblConnection = new Label();
            grpRequests = new GroupBox();
            lblCode = new Label();
            cboCode = new ComboBox();
            btnCheckStatus = new Button();
            btnListComplaints = new Button();
            lblMessage = new Label();
            txtMessage = new TextBox();
            btnSend = new Button();
            grpComplaints = new GroupBox();
            dgvComplaints = new DataGridView();
            colCode = new DataGridViewTextBoxColumn();
            colTitle = new DataGridViewTextBoxColumn();
            colStatus = new DataGridViewTextBoxColumn();
            colPriority = new DataGridViewTextBoxColumn();
            colDate = new DataGridViewTextBoxColumn();
            grpHistory = new GroupBox();
            lstMessages = new ListBox();
            pnlHeader.SuspendLayout();
            grpConnection.SuspendLayout();
            grpRequests.SuspendLayout();
            grpComplaints.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvComplaints).BeginInit();
            grpHistory.SuspendLayout();
            SuspendLayout();

            pnlHeader.BackColor = Color.FromArgb(42, 66, 180);
            pnlHeader.Controls.Add(lblHeader);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(900, 60);
            pnlHeader.TabIndex = 0;

            lblHeader.AutoSize = true;
            lblHeader.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblHeader.ForeColor = Color.White;
            lblHeader.Location = new Point(16, 14);
            lblHeader.Name = "lblHeader";
            lblHeader.Size = new Size(380, 35);
            lblHeader.TabIndex = 0;
            lblHeader.Text = "Live Support - Help Desk Client";

            grpConnection.Controls.Add(lblServer);
            grpConnection.Controls.Add(txtServer);
            grpConnection.Controls.Add(lblPort);
            grpConnection.Controls.Add(txtPort);
            grpConnection.Controls.Add(lblStudent);
            grpConnection.Controls.Add(txtStudentId);
            grpConnection.Controls.Add(btnConnect);
            grpConnection.Controls.Add(btnDisconnect);
            grpConnection.Controls.Add(lblConnection);
            grpConnection.Font = new Font("Segoe UI", 9.5F);
            grpConnection.Location = new Point(12, 70);
            grpConnection.Name = "grpConnection";
            grpConnection.Size = new Size(876, 100);
            grpConnection.TabIndex = 1;
            grpConnection.TabStop = false;
            grpConnection.Text = "Connection";

            lblServer.AutoSize = true;
            lblServer.Location = new Point(12, 32);
            lblServer.Name = "lblServer";
            lblServer.Size = new Size(74, 21);
            lblServer.TabIndex = 0;
            lblServer.Text = "Server IP:";

            txtServer.Location = new Point(90, 28);
            txtServer.MaxLength = 100;
            txtServer.Name = "txtServer";
            txtServer.Size = new Size(150, 29);
            txtServer.TabIndex = 1;
            txtServer.Text = "127.0.0.1";

            lblPort.AutoSize = true;
            lblPort.Location = new Point(252, 32);
            lblPort.Name = "lblPort";
            lblPort.Size = new Size(41, 21);
            lblPort.TabIndex = 2;
            lblPort.Text = "Port:";

            txtPort.Location = new Point(296, 28);
            txtPort.MaxLength = 5;
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(70, 29);
            txtPort.TabIndex = 3;
            txtPort.Text = "5050";

            lblStudent.AutoSize = true;
            lblStudent.Location = new Point(378, 32);
            lblStudent.Name = "lblStudent";
            lblStudent.Size = new Size(88, 21);
            lblStudent.TabIndex = 4;
            lblStudent.Text = "Student ID:";

            txtStudentId.Location = new Point(468, 28);
            txtStudentId.MaxLength = 20;
            txtStudentId.Name = "txtStudentId";
            txtStudentId.Size = new Size(100, 29);
            txtStudentId.TabIndex = 5;

            btnConnect.BackColor = Color.FromArgb(22, 163, 74);
            btnConnect.FlatStyle = FlatStyle.Flat;
            btnConnect.ForeColor = Color.White;
            btnConnect.Location = new Point(585, 25);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(130, 34);
            btnConnect.TabIndex = 6;
            btnConnect.Text = "Connect";
            btnConnect.UseVisualStyleBackColor = false;
            btnConnect.Click += btnConnect_Click;

            btnDisconnect.BackColor = Color.FromArgb(220, 38, 38);
            btnDisconnect.Enabled = false;
            btnDisconnect.FlatStyle = FlatStyle.Flat;
            btnDisconnect.ForeColor = Color.White;
            btnDisconnect.Location = new Point(725, 25);
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Size = new Size(130, 34);
            btnDisconnect.TabIndex = 7;
            btnDisconnect.Text = "Disconnect";
            btnDisconnect.UseVisualStyleBackColor = false;
            btnDisconnect.Click += btnDisconnect_Click;

            lblConnection.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblConnection.ForeColor = Color.FromArgb(220, 38, 38);
            lblConnection.Location = new Point(12, 68);
            lblConnection.Name = "lblConnection";
            lblConnection.Size = new Size(850, 24);
            lblConnection.TabIndex = 8;
            lblConnection.Text = "Not connected";

            grpRequests.Controls.Add(lblCode);
            grpRequests.Controls.Add(cboCode);
            grpRequests.Controls.Add(btnCheckStatus);
            grpRequests.Controls.Add(btnListComplaints);
            grpRequests.Controls.Add(lblMessage);
            grpRequests.Controls.Add(txtMessage);
            grpRequests.Controls.Add(btnSend);
            grpRequests.Font = new Font("Segoe UI", 9.5F);
            grpRequests.Location = new Point(12, 176);
            grpRequests.Name = "grpRequests";
            grpRequests.Size = new Size(876, 110);
            grpRequests.TabIndex = 2;
            grpRequests.TabStop = false;
            grpRequests.Text = "Requests";

            lblCode.AutoSize = true;
            lblCode.Location = new Point(12, 32);
            lblCode.Name = "lblCode";
            lblCode.Size = new Size(122, 21);
            lblCode.TabIndex = 0;
            lblCode.Text = "Complaint code:";

            cboCode.Location = new Point(136, 28);
            cboCode.MaxLength = 10;
            cboCode.Name = "cboCode";
            cboCode.Size = new Size(110, 29);
            cboCode.TabIndex = 1;

            btnCheckStatus.BackColor = Color.FromArgb(42, 66, 180);
            btnCheckStatus.FlatStyle = FlatStyle.Flat;
            btnCheckStatus.ForeColor = Color.White;
            btnCheckStatus.Location = new Point(258, 25);
            btnCheckStatus.Name = "btnCheckStatus";
            btnCheckStatus.Size = new Size(150, 34);
            btnCheckStatus.TabIndex = 2;
            btnCheckStatus.Text = "Check Status";
            btnCheckStatus.UseVisualStyleBackColor = false;
            btnCheckStatus.Click += btnCheckStatus_Click;

            btnListComplaints.BackColor = Color.FromArgb(42, 66, 180);
            btnListComplaints.FlatStyle = FlatStyle.Flat;
            btnListComplaints.ForeColor = Color.White;
            btnListComplaints.Location = new Point(418, 25);
            btnListComplaints.Name = "btnListComplaints";
            btnListComplaints.Size = new Size(200, 34);
            btnListComplaints.TabIndex = 3;
            btnListComplaints.Text = "Get My Complaints";
            btnListComplaints.UseVisualStyleBackColor = false;
            btnListComplaints.Click += btnListComplaints_Click;

            lblMessage.AutoSize = true;
            lblMessage.Location = new Point(12, 72);
            lblMessage.Name = "lblMessage";
            lblMessage.Size = new Size(74, 21);
            lblMessage.TabIndex = 4;
            lblMessage.Text = "Message:";

            txtMessage.Location = new Point(136, 68);
            txtMessage.MaxLength = 500;
            txtMessage.Name = "txtMessage";
            txtMessage.Size = new Size(579, 29);
            txtMessage.TabIndex = 5;

            btnSend.BackColor = Color.FromArgb(14, 18, 62);
            btnSend.FlatStyle = FlatStyle.Flat;
            btnSend.ForeColor = Color.White;
            btnSend.Location = new Point(725, 65);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(130, 34);
            btnSend.TabIndex = 6;
            btnSend.Text = "Send to Help Desk";
            btnSend.UseVisualStyleBackColor = false;
            btnSend.Click += btnSend_Click;

            grpComplaints.Controls.Add(dgvComplaints);
            grpComplaints.Font = new Font("Segoe UI", 9.5F);
            grpComplaints.Location = new Point(12, 292);
            grpComplaints.Name = "grpComplaints";
            grpComplaints.Size = new Size(430, 336);
            grpComplaints.TabIndex = 3;
            grpComplaints.TabStop = false;
            grpComplaints.Text = "My Complaints (from the server)";

            dgvComplaints.AllowUserToAddRows = false;
            dgvComplaints.AllowUserToDeleteRows = false;
            dgvComplaints.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvComplaints.BackgroundColor = Color.White;
            dgvComplaints.Columns.AddRange(new DataGridViewColumn[] { colCode, colTitle, colStatus, colPriority, colDate });
            dgvComplaints.Dock = DockStyle.Fill;
            dgvComplaints.MultiSelect = false;
            dgvComplaints.Name = "dgvComplaints";
            dgvComplaints.ReadOnly = true;
            dgvComplaints.RowHeadersVisible = false;
            dgvComplaints.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvComplaints.TabIndex = 0;
            dgvComplaints.CellClick += dgvComplaints_CellClick;

            colCode.FillWeight = 50F;
            colCode.HeaderText = "Code";
            colCode.Name = "colCode";
            colCode.ReadOnly = true;

            colTitle.FillWeight = 130F;
            colTitle.HeaderText = "Title";
            colTitle.Name = "colTitle";
            colTitle.ReadOnly = true;

            colStatus.FillWeight = 75F;
            colStatus.HeaderText = "Status";
            colStatus.Name = "colStatus";
            colStatus.ReadOnly = true;

            colPriority.FillWeight = 60F;
            colPriority.HeaderText = "Priority";
            colPriority.Name = "colPriority";
            colPriority.ReadOnly = true;

            colDate.FillWeight = 70F;
            colDate.HeaderText = "Date";
            colDate.Name = "colDate";
            colDate.ReadOnly = true;

            grpHistory.Controls.Add(lstMessages);
            grpHistory.Font = new Font("Segoe UI", 9.5F);
            grpHistory.Location = new Point(450, 292);
            grpHistory.Name = "grpHistory";
            grpHistory.Size = new Size(438, 336);
            grpHistory.TabIndex = 4;
            grpHistory.TabStop = false;
            grpHistory.Text = "Messages and Notifications";

            lstMessages.Dock = DockStyle.Fill;
            lstMessages.Font = new Font("Segoe UI", 9F);
            lstMessages.FormattingEnabled = true;
            lstMessages.HorizontalScrollbar = true;
            lstMessages.Name = "lstMessages";
            lstMessages.TabIndex = 0;

            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(900, 640);
            Controls.Add(grpHistory);
            Controls.Add(grpComplaints);
            Controls.Add(grpRequests);
            Controls.Add(grpConnection);
            Controls.Add(pnlHeader);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "ClientForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Live Support";
            FormClosing += ClientForm_FormClosing;
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            grpConnection.ResumeLayout(false);
            grpConnection.PerformLayout();
            grpRequests.ResumeLayout(false);
            grpRequests.PerformLayout();
            grpComplaints.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvComplaints).EndInit();
            grpHistory.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Panel pnlHeader;
        private Label lblHeader;
        private GroupBox grpConnection;
        private Label lblServer;
        private TextBox txtServer;
        private Label lblPort;
        private TextBox txtPort;
        private Label lblStudent;
        private TextBox txtStudentId;
        private Button btnConnect;
        private Button btnDisconnect;
        private Label lblConnection;
        private GroupBox grpRequests;
        private Label lblCode;
        private ComboBox cboCode;
        private Button btnCheckStatus;
        private Button btnListComplaints;
        private Label lblMessage;
        private TextBox txtMessage;
        private Button btnSend;
        private GroupBox grpComplaints;
        private DataGridView dgvComplaints;
        private DataGridViewTextBoxColumn colCode;
        private DataGridViewTextBoxColumn colTitle;
        private DataGridViewTextBoxColumn colStatus;
        private DataGridViewTextBoxColumn colPriority;
        private DataGridViewTextBoxColumn colDate;
        private GroupBox grpHistory;
        private ListBox lstMessages;
    }
}
