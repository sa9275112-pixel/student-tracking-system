using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;

namespace StudentComplaintTracking.Reports
{
    public partial class ReportCenterForm : Form
    {
        private static readonly Color Green = Color.FromArgb(22, 163, 74);
        private static readonly Color Orange = Color.FromArgb(217, 119, 6);
        private static readonly Color Red = Color.FromArgb(220, 38, 38);

        private CancellationTokenSource? _reportCts;
        private CancellationTokenSource? _importCts;
        private ReportResult? _lastReport;
        private bool _closeRequested;

        public ReportCenterForm()
        {
            InitializeComponent();
        }

        public bool IsBusy => _reportCts != null || _importCts != null;

        private async void btnGenerate_Click(object sender, EventArgs e)
        {
            _reportCts = new CancellationTokenSource();
            CancellationToken token = _reportCts.Token;
            SetReportRunning(true);
            progressReport.Value = 0;
            SetReportStatus("Processing: loading complaints from the database...", Orange);

            var progress = new Progress<int>(percent =>
            {
                if (_reportCts == null)
                    return;
                progressReport.Value = Math.Max(progressReport.Value, percent);
                lblReportStatus.Text = "In progress: analysing complaints... " + percent + "%";
            });

            try
            {
                List<ReportRow> rows = await ComplaintQueries.GetReportRowsAsync(token);
                SetReportStatus("In progress: analysing " + rows.Count + " complaints...", Orange);

                ReportResult result = await ReportBuilder.BuildAsync(rows, progress, token);

                _lastReport = result;
                dgvCategories.DataSource = result.Categories.Values.OrderByDescending(c => c.Total).ToList();
                txtSummary.Text = result.ToText();
                progressReport.Value = 100;
                SetReportStatus("Completed: " + result.Total + " complaints analysed by " + result.WorkerCount + " worker tasks.", Green);
            }
            catch (OperationCanceledException)
            {
                progressReport.Value = 0;
                SetReportStatus("Cancelled: the report was not generated.", Orange);
            }
            catch (SqlException ex)
            {
                progressReport.Value = 0;
                SetReportStatus("Failed: " + DbErrors.Describe(ex), Red);
            }
            catch (Exception ex)
            {
                progressReport.Value = 0;
                SetReportStatus("Failed: " + ex.Message, Red);
            }
            finally
            {
                _reportCts.Dispose();
                _reportCts = null;
                SetReportRunning(false);
                CloseIfRequested();
            }
        }

        private void btnCancelReport_Click(object sender, EventArgs e)
        {
            _reportCts?.Cancel();
            btnCancelReport.Enabled = false;
            SetReportStatus("Cancelling...", Orange);
        }

        private async void btnSaveReport_Click(object sender, EventArgs e)
        {
            if (_lastReport == null)
            {
                MessageBox.Show("Please generate the report first.", "No report", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt",
                FileName = "complaints_report_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".txt"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            btnSaveReport.Enabled = false;
            try
            {
                await File.WriteAllTextAsync(dialog.FileName, _lastReport.ToText());
                SetReportStatus("Completed: report saved to " + dialog.FileName, Green);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SetReportStatus("Failed: the report could not be saved. " + ex.Message, Red);
            }
            finally
            {
                btnSaveReport.Enabled = _reportCts == null;
            }
        }

        private void btnCreateSample_Click(object sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "sample_complaints.csv"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            string path = dialog.FileName;
            int rows = (int)nudRows.Value;
            bool includeInvalid = chkInvalid.Checked;

            _importCts = new CancellationTokenSource();
            CancellationToken token = _importCts.Token;
            SetImportRunning(true);
            progressImport.Value = 0;
            SetImportStatus("Processing: creating the sample file on a worker thread...", Orange);

            var thread = new Thread(() => CreateSampleFile(path, rows, includeInvalid, token));
            thread.IsBackground = true;
            thread.Name = "Sample CSV writer";
            thread.Start();
        }

        private void CreateSampleFile(string path, int rows, bool includeInvalid, CancellationToken token)
        {
            try
            {
                CsvImporter.WriteSampleFile(path, rows, includeInvalid, ShowSampleProgress, token);
                SampleFinished("Completed: sample file with " + rows + " rows created: " + path, Green);
            }
            catch (OperationCanceledException)
            {
                string text = "Cancelled: the sample file was not created.";
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                    text += " The partial file could not be deleted.";
                }
                SampleFinished(text, Orange);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SampleFinished("Failed: " + ex.Message, Red);
            }
        }

        private void ShowSampleProgress(int percent)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                Invoke(new Action(() => ShowSampleProgress(percent)));
                return;
            }

            progressImport.Value = percent;
            lblImportStatus.Text = "In progress: creating the sample file... " + percent + "%";
        }

        private void SampleFinished(string text, Color color)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SampleFinished(text, color)));
                return;
            }

            _importCts?.Dispose();
            _importCts = null;
            SetImportRunning(false);
            SetImportStatus(text, color);
            lstImportLog.Items.Add(text);
            CloseIfRequested();
        }

        private async void btnImport_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                Title = "Choose the CSV file to import"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            string path = dialog.FileName;
            _importCts = new CancellationTokenSource();
            CancellationToken token = _importCts.Token;
            SetImportRunning(true);
            lstImportLog.Items.Clear();
            progressImport.Value = 0;
            SetImportStatus("Processing: reading " + Path.GetFileName(path) + "...", Orange);

            var result = new ImportResult();
            var progress = new Progress<ImportProgress>(p =>
            {
                if (_importCts == null)
                    return;
                progressImport.Value = Math.Max(progressImport.Value, p.Percent);
                lblImportStatus.Text = "In progress: " + p.Percent + "%  -  imported " + p.Imported + ", rejected " + p.Failed;
                if (p.Message != null)
                    lstImportLog.Items.Add(p.Message);
            });

            try
            {
                await Task.Run(() => CsvImporter.ImportAsync(path, result, progress, token));
                progressImport.Value = 100;
                SetImportStatus("Completed: " + result.Imported + " of " + result.Total + " rows imported, " +
                                result.Failed + " rejected (" + CsvImporter.WorkerCount + " parallel workers).", Green);
            }
            catch (OperationCanceledException)
            {
                SetImportStatus("Cancelled: " + result.Imported + " complaints were imported before cancelling. " +
                                "Every row is saved in its own transaction, so no half-saved complaint exists.", Orange);
            }
            catch (InvalidDataException ex)
            {
                SetImportStatus("Failed: " + ex.Message, Red);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SetImportStatus("Failed: the file could not be read. " + ex.Message, Red);
            }
            catch (SqlException ex)
            {
                SetImportStatus("Failed: " + DbErrors.Describe(ex), Red);
            }
            finally
            {
                _importCts.Dispose();
                _importCts = null;
                SetImportRunning(false);
                lstImportLog.Items.Add(lblImportStatus.Text);
                CloseIfRequested();
            }
        }

        private void btnCancelImport_Click(object sender, EventArgs e)
        {
            _importCts?.Cancel();
            btnCancelImport.Enabled = false;
            SetImportStatus("Cancelling...", Orange);
        }

        private void SetReportRunning(bool running)
        {
            btnGenerate.Enabled = !running;
            btnCancelReport.Enabled = running;
            btnSaveReport.Enabled = !running && _lastReport != null;
        }

        private void SetImportRunning(bool running)
        {
            btnCreateSample.Enabled = !running;
            btnImport.Enabled = !running;
            nudRows.Enabled = !running;
            chkInvalid.Enabled = !running;
            btnCancelImport.Enabled = running;
        }

        private void SetReportStatus(string text, Color color)
        {
            lblReportStatus.Text = text;
            lblReportStatus.ForeColor = color;
        }

        private void SetImportStatus(string text, Color color)
        {
            lblImportStatus.Text = text;
            lblImportStatus.ForeColor = color;
        }

        private void CloseIfRequested()
        {
            if (_closeRequested && !IsBusy)
                Close();
        }

        private void ReportCenterForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!IsBusy)
                return;

            e.Cancel = true;
            _closeRequested = true;
            _reportCts?.Cancel();
            _importCts?.Cancel();
            SetReportStatus("Cancelling before closing...", Orange);
        }
    }
}
