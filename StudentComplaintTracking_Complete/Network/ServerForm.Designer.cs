namespace StudentComplaintTracking.Network
{
    partial class ServerForm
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
            grpSettings = new GroupBox();
            lblAddress = new Label();
            cboAddress = new ComboBox();
            lblPort = new Label();
            txtPort = new TextBox();
            btnStart = new Button();
            btnStop = new Button();
            lblStatus = new Label();
            lblIpInfo = new Label();
            grpClients = new GroupBox();
            dgvClients = new DataGridView();
            colId = new DataGridViewTextBoxColumn();
            colStudentId = new DataGridViewTextBoxColumn();
            colName = new DataGridViewTextBoxColumn();
            colEndPoint = new DataGridViewTextBoxColumn();
            colConnectedAt = new DataGridViewTextBoxColumn();
            colMessages = new DataGridViewTextBoxColumn();
            grpSend = new GroupBox();
            lblMessage = new Label();
            txtMessage = new TextBox();
            btnSendSelected = new Button();
            btnBroadcast = new Button();
            grpLog = new GroupBox();
            lstLog = new ListBox();
            lblStats = new Label();
            btnClearLog = new Button();
            pnlHeader.SuspendLayout();
            grpSettings.SuspendLayout();
            grpClients.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvClients).BeginInit();
            grpSend.SuspendLayout();
            grpLog.SuspendLayout();
            SuspendLayout();

            pnlHeader.BackColor = Color.FromArgb(14, 18, 62);
            pnlHeader.Controls.Add(lblHeader);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(980, 60);
            pnlHeader.TabIndex = 0;

            lblHeader.AutoSize = true;
            lblHeader.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblHeader.ForeColor = Color.White;
            lblHeader.Location = new Point(16, 14);
            lblHeader.Name = "lblHeader";
            lblHeader.Size = new Size(390, 35);
            lblHeader.TabIndex = 0;
            lblHeader.Text = "Live Help Desk Server (TCP)";

            grpSettings.Controls.Add(lblAddress);
            grpSettings.Controls.Add(cboAddress);
            grpSettings.Controls.Add(lblPort);
            grpSettings.Controls.Add(txtPort);
            grpSettings.Controls.Add(btnStart);
            grpSettings.Controls.Add(btnStop);
            grpSettings.Controls.Add(lblStatus);
            grpSettings.Controls.Add(lblIpInfo);
            grpSettings.Font = new Font("Segoe UI", 9.5F);
            grpSettings.Location = new Point(12, 70);
            grpSettings.Name = "grpSettings";
            grpSettings.Size = new Size(956, 100);
            grpSettings.TabIndex = 1;
            grpSettings.TabStop = false;
            grpSettings.Text = "Server Settings";

            lblAddress.AutoSize = true;
            lblAddress.Location = new Point(15, 32);
            lblAddress.Name = "lblAddress";
            lblAddress.Size = new Size(69, 21);
            lblAddress.TabIndex = 0;
            lblAddress.Text = "Address:";

            cboAddress.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAddress.FormattingEnabled = true;
            cboAddress.Items.AddRange(new object[] { "All network interfaces (0.0.0.0)", "Localhost only (127.0.0.1)" });
            cboAddress.Location = new Point(90, 28);
            cboAddress.Name = "cboAddress";
            cboAddress.Size = new Size(250, 29);
            cboAddress.TabIndex = 1;

            lblPort.AutoSize = true;
            lblPort.Location = new Point(360, 32);
            lblPort.Name = "lblPort";
            lblPort.Size = new Size(41, 21);
            lblPort.TabIndex = 2;
            lblPort.Text = "Port:";

            txtPort.Location = new Point(405, 28);
            txtPort.MaxLength = 5;
            txtPort.Name = "txtPort";
            txtPort.Size = new Size(80, 29);
            txtPort.TabIndex = 3;
            txtPort.Text = "5050";

            btnStart.BackColor = Color.FromArgb(22, 163, 74);
            btnStart.FlatStyle = FlatStyle.Flat;
            btnStart.ForeColor = Color.White;
            btnStart.Location = new Point(505, 25);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(120, 34);
            btnStart.TabIndex = 4;
            btnStart.Text = "Start Server";
            btnStart.UseVisualStyleBackColor = false;
            btnStart.Click += btnStart_Click;

            btnStop.BackColor = Color.FromArgb(220, 38, 38);
            btnStop.Enabled = false;
            btnStop.FlatStyle = FlatStyle.Flat;
            btnStop.ForeColor = Color.White;
            btnStop.Location = new Point(635, 25);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(120, 34);
            btnStop.TabIndex = 5;
            btnStop.Text = "Stop Server";
            btnStop.UseVisualStyleBackColor = false;
            btnStop.Click += btnStop_Click;

            lblStatus.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblStatus.ForeColor = Color.FromArgb(220, 38, 38);
            lblStatus.Location = new Point(770, 30);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(180, 25);
            lblStatus.TabIndex = 6;
            lblStatus.Text = "Stopped";

            lblIpInfo.ForeColor = Color.FromArgb(71, 85, 105);
            lblIpInfo.Location = new Point(15, 68);
            lblIpInfo.Name = "lblIpInfo";
            lblIpInfo.Size = new Size(930, 24);
            lblIpInfo.TabIndex = 7;
            lblIpInfo.Text = "This computer:";

            grpClients.Controls.Add(dgvClients);
            grpClients.Font = new Font("Segoe UI", 9.5F);
            grpClients.Location = new Point(12, 178);
            grpClients.Name = "grpClients";
            grpClients.Size = new Size(600, 250);
            grpClients.TabIndex = 2;
            grpClients.TabStop = false;
            grpClients.Text = "Connected Clients (0)";

            dgvClients.AllowUserToAddRows = false;
            dgvClients.AllowUserToDeleteRows = false;
            dgvClients.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvClients.BackgroundColor = Color.White;
            dgvClients.Columns.AddRange(new DataGridViewColumn[] { colId, colStudentId, colName, colEndPoint, colConnectedAt, colMessages });
            dgvClients.Dock = DockStyle.Fill;
            dgvClients.MultiSelect = false;
            dgvClients.Name = "dgvClients";
            dgvClients.ReadOnly = true;
            dgvClients.RowHeadersVisible = false;
            dgvClients.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvClients.TabIndex = 0;

            colId.FillWeight = 35F;
            colId.HeaderText = "#";
            colId.Name = "colId";
            colId.ReadOnly = true;

            colStudentId.FillWeight = 70F;
            colStudentId.HeaderText = "Student ID";
            colStudentId.Name = "colStudentId";
            colStudentId.ReadOnly = true;

            colName.HeaderText = "Name";
            colName.Name = "colName";
            colName.ReadOnly = true;

            colEndPoint.HeaderText = "Endpoint";
            colEndPoint.Name = "colEndPoint";
            colEndPoint.ReadOnly = true;

            colConnectedAt.FillWeight = 70F;
            colConnectedAt.HeaderText = "Connected";
            colConnectedAt.Name = "colConnectedAt";
            colConnectedAt.ReadOnly = true;

            colMessages.FillWeight = 55F;
            colMessages.HeaderText = "Messages";
            colMessages.Name = "colMessages";
            colMessages.ReadOnly = true;

            grpSend.Controls.Add(lblMessage);
            grpSend.Controls.Add(txtMessage);
            grpSend.Controls.Add(btnSendSelected);
            grpSend.Controls.Add(btnBroadcast);
            grpSend.Font = new Font("Segoe UI", 9.5F);
            grpSend.Location = new Point(620, 178);
            grpSend.Name = "grpSend";
            grpSend.Size = new Size(348, 250);
            grpSend.TabIndex = 3;
            grpSend.TabStop = false;
            grpSend.Text = "Send to Students";

            lblMessage.AutoSize = true;
            lblMessage.Location = new Point(12, 28);
            lblMessage.Name = "lblMessage";
            lblMessage.Size = new Size(74, 21);
            lblMessage.TabIndex = 0;
            lblMessage.Text = "Message:";

            txtMessage.Location = new Point(12, 52);
            txtMessage.MaxLength = 500;
            txtMessage.Multiline = true;
            txtMessage.Name = "txtMessage";
            txtMessage.ScrollBars = ScrollBars.Vertical;
            txtMessage.Size = new Size(322, 110);
            txtMessage.TabIndex = 1;

            btnSendSelected.BackColor = Color.FromArgb(42, 66, 180);
            btnSendSelected.Enabled = false;
            btnSendSelected.FlatStyle = FlatStyle.Flat;
            btnSendSelected.ForeColor = Color.White;
            btnSendSelected.Location = new Point(12, 172);
            btnSendSelected.Name = "btnSendSelected";
            btnSendSelected.Size = new Size(322, 32);
            btnSendSelected.TabIndex = 2;
            btnSendSelected.Text = "Reply to Selected Student";
            btnSendSelected.UseVisualStyleBackColor = false;
            btnSendSelected.Click += btnSendSelected_Click;

            btnBroadcast.BackColor = Color.FromArgb(14, 18, 62);
            btnBroadcast.Enabled = false;
            btnBroadcast.FlatStyle = FlatStyle.Flat;
            btnBroadcast.ForeColor = Color.White;
            btnBroadcast.Location = new Point(12, 210);
            btnBroadcast.Name = "btnBroadcast";
            btnBroadcast.Size = new Size(322, 32);
            btnBroadcast.TabIndex = 3;
            btnBroadcast.Text = "Broadcast Announcement to All";
            btnBroadcast.UseVisualStyleBackColor = false;
            btnBroadcast.Click += btnBroadcast_Click;

            grpLog.Controls.Add(lstLog);
            grpLog.Controls.Add(lblStats);
            grpLog.Controls.Add(btnClearLog);
            grpLog.Font = new Font("Segoe UI", 9.5F);
            grpLog.Location = new Point(12, 436);
            grpLog.Name = "grpLog";
            grpLog.Size = new Size(956, 200);
            grpLog.TabIndex = 4;
            grpLog.TabStop = false;
            grpLog.Text = "Server Log";

            lstLog.Font = new Font("Consolas", 9F);
            lstLog.FormattingEnabled = true;
            lstLog.HorizontalScrollbar = true;
            lstLog.Location = new Point(12, 26);
            lstLog.Name = "lstLog";
            lstLog.Size = new Size(932, 130);
            lstLog.TabIndex = 0;

            lblStats.Location = new Point(12, 165);
            lblStats.Name = "lblStats";
            lblStats.Size = new Size(600, 25);
            lblStats.TabIndex = 1;
            lblStats.Text = "Messages received: 0   |   Messages sent: 0";

            btnClearLog.Location = new Point(834, 162);
            btnClearLog.Name = "btnClearLog";
            btnClearLog.Size = new Size(110, 30);
            btnClearLog.TabIndex = 2;
            btnClearLog.Text = "Clear Log";
            btnClearLog.UseVisualStyleBackColor = true;
            btnClearLog.Click += btnClearLog_Click;

            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(980, 648);
            Controls.Add(grpLog);
            Controls.Add(grpSend);
            Controls.Add(grpClients);
            Controls.Add(grpSettings);
            Controls.Add(pnlHeader);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "ServerForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Live Help Desk Server";
            FormClosing += ServerForm_FormClosing;
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            grpSettings.ResumeLayout(false);
            grpSettings.PerformLayout();
            grpClients.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvClients).EndInit();
            grpSend.ResumeLayout(false);
            grpSend.PerformLayout();
            grpLog.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Panel pnlHeader;
        private Label lblHeader;
        private GroupBox grpSettings;
        private Label lblAddress;
        private ComboBox cboAddress;
        private Label lblPort;
        private TextBox txtPort;
        private Button btnStart;
        private Button btnStop;
        private Label lblStatus;
        private Label lblIpInfo;
        private GroupBox grpClients;
        private DataGridView dgvClients;
        private DataGridViewTextBoxColumn colId;
        private DataGridViewTextBoxColumn colStudentId;
        private DataGridViewTextBoxColumn colName;
        private DataGridViewTextBoxColumn colEndPoint;
        private DataGridViewTextBoxColumn colConnectedAt;
        private DataGridViewTextBoxColumn colMessages;
        private GroupBox grpSend;
        private Label lblMessage;
        private TextBox txtMessage;
        private Button btnSendSelected;
        private Button btnBroadcast;
        private GroupBox grpLog;
        private ListBox lstLog;
        private Label lblStats;
        private Button btnClearLog;
    }
}
