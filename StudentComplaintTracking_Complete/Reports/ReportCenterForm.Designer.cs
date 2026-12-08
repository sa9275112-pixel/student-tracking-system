namespace StudentComplaintTracking.Reports
{
    partial class ReportCenterForm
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
            grpReport = new GroupBox();
            btnGenerate = new Button();
            btnCancelReport = new Button();
            btnSaveReport = new Button();
            lblReportStatus = new Label();
            progressReport = new ProgressBar();
            dgvCategories = new DataGridView();
            txtSummary = new TextBox();
            grpImport = new GroupBox();
            lblRows = new Label();
            nudRows = new NumericUpDown();
            chkInvalid = new CheckBox();
            btnCreateSample = new Button();
            btnImport = new Button();
            btnCancelImport = new Button();
            progressImport = new ProgressBar();
            lblImportStatus = new Label();
            lstImportLog = new ListBox();
            pnlHeader.SuspendLayout();
            grpReport.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvCategories).BeginInit();
            grpImport.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudRows).BeginInit();
            SuspendLayout();

            pnlHeader.BackColor = Color.FromArgb(14, 18, 62);
            pnlHeader.Controls.Add(lblHeader);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(1000, 60);
            pnlHeader.TabIndex = 0;

            lblHeader.AutoSize = true;
            lblHeader.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblHeader.ForeColor = Color.White;
            lblHeader.Location = new Point(16, 14);
            lblHeader.Name = "lblHeader";
            lblHeader.Size = new Size(290, 35);
            lblHeader.TabIndex = 0;
            lblHeader.Text = "Reports & Data Tools";

            grpReport.Controls.Add(btnGenerate);
            grpReport.Controls.Add(btnCancelReport);
            grpReport.Controls.Add(btnSaveReport);
            grpReport.Controls.Add(lblReportStatus);
            grpReport.Controls.Add(progressReport);
            grpReport.Controls.Add(dgvCategories);
            grpReport.Controls.Add(txtSummary);
            grpReport.Font = new Font("Segoe UI", 9.5F);
            grpReport.Location = new Point(12, 70);
            grpReport.Name = "grpReport";
            grpReport.Size = new Size(976, 330);
            grpReport.TabIndex = 1;
            grpReport.TabStop = false;
            grpReport.Text = "1. Complaint Analysis Report";

            btnGenerate.BackColor = Color.FromArgb(42, 66, 180);
            btnGenerate.FlatStyle = FlatStyle.Flat;
            btnGenerate.ForeColor = Color.White;
            btnGenerate.Location = new Point(15, 28);
            btnGenerate.Name = "btnGenerate";
            btnGenerate.Size = new Size(170, 34);
            btnGenerate.TabIndex = 0;
            btnGenerate.Text = "Generate Report";
            btnGenerate.UseVisualStyleBackColor = false;
            btnGenerate.Click += btnGenerate_Click;

            btnCancelReport.Enabled = false;
            btnCancelReport.Location = new Point(195, 28);
            btnCancelReport.Name = "btnCancelReport";
            btnCancelReport.Size = new Size(110, 34);
            btnCancelReport.TabIndex = 1;
            btnCancelReport.Text = "Cancel";
            btnCancelReport.UseVisualStyleBackColor = true;
            btnCancelReport.Click += btnCancelReport_Click;

            btnSaveReport.Enabled = false;
            btnSaveReport.Location = new Point(315, 28);
            btnSaveReport.Name = "btnSaveReport";
            btnSaveReport.Size = new Size(150, 34);
            btnSaveReport.TabIndex = 2;
            btnSaveReport.Text = "Save Report...";
            btnSaveReport.UseVisualStyleBackColor = true;
            btnSaveReport.Click += btnSaveReport_Click;

            lblReportStatus.Location = new Point(480, 34);
            lblReportStatus.Name = "lblReportStatus";
            lblReportStatus.Size = new Size(480, 24);
            lblReportStatus.TabIndex = 3;
            lblReportStatus.Text = "Ready";

            progressReport.Location = new Point(15, 70);
            progressReport.Name = "progressReport";
            progressReport.Size = new Size(946, 22);
            progressReport.TabIndex = 4;

            dgvCategories.AllowUserToAddRows = false;
            dgvCategories.AllowUserToDeleteRows = false;
            dgvCategories.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvCategories.BackgroundColor = Color.White;
            dgvCategories.Location = new Point(15, 100);
            dgvCategories.Name = "dgvCategories";
            dgvCategories.ReadOnly = true;
            dgvCategories.RowHeadersVisible = false;
            dgvCategories.Size = new Size(470, 215);
            dgvCategories.TabIndex = 5;

            txtSummary.Font = new Font("Consolas", 9F);
            txtSummary.Location = new Point(495, 100);
            txtSummary.Multiline = true;
            txtSummary.Name = "txtSummary";
            txtSummary.ReadOnly = true;
            txtSummary.ScrollBars = ScrollBars.Vertical;
            txtSummary.Size = new Size(466, 215);
            txtSummary.TabIndex = 6;

            grpImport.Controls.Add(lblRows);
            grpImport.Controls.Add(nudRows);
            grpImport.Controls.Add(chkInvalid);
            grpImport.Controls.Add(btnCreateSample);
            grpImport.Controls.Add(btnImport);
            grpImport.Controls.Add(btnCancelImport);
            grpImport.Controls.Add(progressImport);
            grpImport.Controls.Add(lblImportStatus);
            grpImport.Controls.Add(lstImportLog);
            grpImport.Font = new Font("Segoe UI", 9.5F);
            grpImport.Location = new Point(12, 408);
            grpImport.Name = "grpImport";
            grpImport.Size = new Size(976, 282);
            grpImport.TabIndex = 2;
            grpImport.TabStop = false;
            grpImport.Text = "2. Bulk Import Complaints (CSV)";

            lblRows.AutoSize = true;
            lblRows.Location = new Point(15, 34);
            lblRows.Name = "lblRows";
            lblRows.Size = new Size(48, 21);
            lblRows.TabIndex = 0;
            lblRows.Text = "Rows:";

            nudRows.Increment = new decimal(new int[] { 100, 0, 0, 0 });
            nudRows.Location = new Point(68, 30);
            nudRows.Maximum = new decimal(new int[] { 50000, 0, 0, 0 });
            nudRows.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
            nudRows.Name = "nudRows";
            nudRows.Size = new Size(90, 29);
            nudRows.TabIndex = 1;
            nudRows.Value = new decimal(new int[] { 500, 0, 0, 0 });

            chkInvalid.AutoSize = true;
            chkInvalid.Checked = true;
            chkInvalid.CheckState = CheckState.Checked;
            chkInvalid.Location = new Point(172, 32);
            chkInvalid.Name = "chkInvalid";
            chkInvalid.Size = new Size(205, 25);
            chkInvalid.TabIndex = 2;
            chkInvalid.Text = "Include some invalid rows";
            chkInvalid.UseVisualStyleBackColor = true;

            btnCreateSample.Location = new Point(390, 28);
            btnCreateSample.Name = "btnCreateSample";
            btnCreateSample.Size = new Size(180, 34);
            btnCreateSample.TabIndex = 3;
            btnCreateSample.Text = "Create Sample CSV...";
            btnCreateSample.UseVisualStyleBackColor = true;
            btnCreateSample.Click += btnCreateSample_Click;

            btnImport.BackColor = Color.FromArgb(42, 66, 180);
            btnImport.FlatStyle = FlatStyle.Flat;
            btnImport.ForeColor = Color.White;
            btnImport.Location = new Point(580, 28);
            btnImport.Name = "btnImport";
            btnImport.Size = new Size(160, 34);
            btnImport.TabIndex = 4;
            btnImport.Text = "Import CSV...";
            btnImport.UseVisualStyleBackColor = false;
            btnImport.Click += btnImport_Click;

            btnCancelImport.Enabled = false;
            btnCancelImport.Location = new Point(750, 28);
            btnCancelImport.Name = "btnCancelImport";
            btnCancelImport.Size = new Size(110, 34);
            btnCancelImport.TabIndex = 5;
            btnCancelImport.Text = "Cancel";
            btnCancelImport.UseVisualStyleBackColor = true;
            btnCancelImport.Click += btnCancelImport_Click;

            progressImport.Location = new Point(15, 72);
            progressImport.Name = "progressImport";
            progressImport.Size = new Size(946, 22);
            progressImport.TabIndex = 6;

            lblImportStatus.Location = new Point(15, 100);
            lblImportStatus.Name = "lblImportStatus";
            lblImportStatus.Size = new Size(946, 24);
            lblImportStatus.TabIndex = 7;
            lblImportStatus.Text = "Ready";

            lstImportLog.FormattingEnabled = true;
            lstImportLog.HorizontalScrollbar = true;
            lstImportLog.Location = new Point(15, 128);
            lstImportLog.Name = "lstImportLog";
            lstImportLog.Size = new Size(946, 140);
            lstImportLog.TabIndex = 8;

            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(1000, 700);
            Controls.Add(grpImport);
            Controls.Add(grpReport);
            Controls.Add(pnlHeader);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "ReportCenterForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Reports & Data Tools";
            FormClosing += ReportCenterForm_FormClosing;
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            grpReport.ResumeLayout(false);
            grpReport.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgvCategories).EndInit();
            grpImport.ResumeLayout(false);
            grpImport.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudRows).EndInit();
            ResumeLayout(false);
        }

        private Panel pnlHeader;
        private Label lblHeader;
        private GroupBox grpReport;
        private Button btnGenerate;
        private Button btnCancelReport;
        private Button btnSaveReport;
        private Label lblReportStatus;
        private ProgressBar progressReport;
        private DataGridView dgvCategories;
        private TextBox txtSummary;
        private GroupBox grpImport;
        private Label lblRows;
        private NumericUpDown nudRows;
        private CheckBox chkInvalid;
        private Button btnCreateSample;
        private Button btnImport;
        private Button btnCancelImport;
        private ProgressBar progressImport;
        private Label lblImportStatus;
        private ListBox lstImportLog;
    }
}
