using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace StudentComplaintTracking.Network
{
    public partial class ClientForm : Form
    {
        private TcpClient? _tcp;
        private NetworkStream? _stream;
        private CancellationTokenSource? _cts;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private readonly bool _standalone;
        private bool _closing;

        public bool IsConnected => _tcp != null;

        public ClientForm(string? studentId = null)
        {
            InitializeComponent();
            _standalone = studentId == null;
            if (studentId != null)
            {
                txtStudentId.Text = studentId;
                txtStudentId.ReadOnly = true;
            }
            txtPort.Text = NetHelper.DefaultPort.ToString();
            UpdateButtons(false);
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (IsConnected)
            {
                MessageBox.Show("You are already connected.", "Live Support", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string host = txtServer.Text.Trim();
            string studentId = txtStudentId.Text.Trim();

            if (host == "")
            {
                Warn("Please enter the server address (for example 127.0.0.1).");
                txtServer.Focus();
                return;
            }
            if (!NetHelper.TryParsePort(txtPort.Text, out int port))
            {
                Warn("Please enter a valid port number (1 - 65535).");
                txtPort.Focus();
                return;
            }
            if (!Regex.IsMatch(studentId, "^[A-Za-z0-9]{1,20}$"))
            {
                Warn("Please enter a valid student ID (letters and digits only, for example S1001).");
                txtStudentId.Focus();
                return;
            }

            btnConnect.Enabled = false;
            SetConnectionText("Connecting to " + host + ":" + port + " ...", Color.DarkOrange);

            var tcp = new TcpClient();
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await tcp.ConnectAsync(host, port, timeout.Token);

                _tcp = tcp;
                _stream = tcp.GetStream();
                _cts = new CancellationTokenSource();

                NetworkStream stream = _stream;
                CancellationToken token = _cts.Token;
                _ = Task.Run(() => ReceiveLoopAsync(stream, token));

                UpdateButtons(true);
                SetConnectionText("Connected to " + host + ":" + port + " - checking student ID...", Color.FromArgb(22, 163, 74));
                AddLine("Connected to " + host + ":" + port);

                await SendAsync("HELLO|" + studentId);
            }
            catch (OperationCanceledException)
            {
                ConnectFailed(tcp, "The server did not answer within 5 seconds. Check the address and port.");
            }
            catch (SocketException ex)
            {
                ConnectFailed(tcp, "Connection failed: " + ex.Message + " Make sure the server is running and the address and port are correct.");
            }
            catch (IOException ex)
            {
                ConnectFailed(tcp, "Connection failed: " + ex.Message);
            }
        }

        private void ConnectFailed(TcpClient tcp, string reason)
        {
            tcp.Close();
            CloseConnection();
            UpdateButtons(false);
            SetConnectionText("Not connected - connection failed", Color.FromArgb(220, 38, 38));
            AddLine(reason);
            MessageBox.Show(reason, "Connection failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            await DisconnectAsync();
        }

        private async void btnCheckStatus_Click(object sender, EventArgs e)
        {
            string code = cboCode.Text.Trim().ToUpperInvariant();
            if (!Regex.IsMatch(code, "^C[0-9]{1,9}$"))
            {
                Warn("Please enter a complaint code like C001.");
                cboCode.Focus();
                return;
            }
            await SendRequestAsync("STATUS|" + code, "Asked for the status of " + code);
        }

        private async void btnListComplaints_Click(object sender, EventArgs e)
        {
            await SendRequestAsync("LIST|", "Asked for my complaints");
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            string text = txtMessage.Text.Trim();
            if (text == "")
            {
                Warn("Please write a message first.");
                txtMessage.Focus();
                return;
            }

            if (await SendRequestAsync("MSG|" + text, "Me: " + text))
                txtMessage.Clear();
        }

        private void dgvComplaints_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                cboCode.Text = dgvComplaints.Rows[e.RowIndex].Cells[colCode.Index].Value?.ToString();
        }

        private async Task<bool> SendRequestAsync(string message, string logText)
        {
            if (!IsConnected)
            {
                Warn("You are not connected to the server. Please connect first.");
                return false;
            }

            try
            {
                await SendAsync(message);
                AddLine(logText);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                AddLine("Could not send the message: " + ex.Message);
                return false;
            }
        }

        private async Task SendAsync(string message)
        {
            NetworkStream? stream = _stream;
            if (stream == null)
                throw new InvalidOperationException("Not connected to the server.");

            await _sendLock.WaitAsync();
            try
            {
                await NetHelper.SendAsync(stream, message, CancellationToken.None);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(NetworkStream stream, CancellationToken token)
        {
            string reason = "The server closed the connection.";
            try
            {
                while (!token.IsCancellationRequested)
                {
                    string? message = await NetHelper.ReceiveAsync(stream, token);
                    if (message == null)
                        break;

                    ShowServerMessage(message);

                    if (message.StartsWith("SHUTDOWN|"))
                    {
                        reason = "The server was stopped.";
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                reason = "Disconnected from the server.";
            }
            catch (IOException ex)
            {
                reason = token.IsCancellationRequested ? "Disconnected from the server." : "Connection lost: " + ex.Message;
            }
            catch (ObjectDisposedException)
            {
                reason = "Disconnected from the server.";
            }
            catch (InvalidOperationException)
            {
                reason = "Disconnected from the server.";
            }
            finally
            {
                ConnectionEnded(stream, reason);
            }
        }

        private void ShowServerMessage(string message)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                Invoke(new Action(() => ShowServerMessage(message)));
                return;
            }

            var (type, data) = NetHelper.Split(message);
            switch (type)
            {
                case "WELCOME":
                    SetConnectionText("Connected as " + data + " (" + txtStudentId.Text.Trim() + ") to " +
                        txtServer.Text.Trim() + ":" + txtPort.Text.Trim(), Color.FromArgb(22, 163, 74));
                    AddLine("Server: Welcome " + data + "!");
                    _ = SendRequestAsync("LIST|", "Asked for my complaints");
                    break;
                case "STATUS":
                    AddLine("Status: " + data);
                    break;
                case "LIST":
                    int count = FillComplaints(data);
                    AddLine("Server sent " + count + " complaint(s).");
                    break;
                case "ACK":
                    AddLine("Confirmation: " + data);
                    break;
                case "NOTIFY":
                    AddLine("NOTIFICATION: " + data);
                    BringToUser();
                    _ = SendRequestAsync("LIST|", "Refreshing my complaints");
                    break;
                case "BROADCAST":
                    AddLine("ANNOUNCEMENT: " + data);
                    BringToUser();
                    break;
                case "ADMIN":
                    AddLine("Help desk: " + data);
                    BringToUser();
                    break;
                case "ERROR":
                    AddLine("Error: " + data);
                    break;
                case "SHUTDOWN":
                    AddLine("Server: " + data);
                    break;
                default:
                    AddLine("Server: " + message);
                    break;
            }
        }

        private void ConnectionEnded(NetworkStream stream, string reason)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => ConnectionEnded(stream, reason)));
                return;
            }

            if (stream != _stream)
                return;

            CloseConnection();
            UpdateButtons(false);
            SetConnectionText("Not connected - " + reason, Color.FromArgb(220, 38, 38));
            AddLine(reason);
        }

        private int FillComplaints(string data)
        {
            dgvComplaints.Rows.Clear();
            cboCode.Items.Clear();

            foreach (string line in data.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = line.Split('\t');
                if (parts.Length != 5)
                    continue;

                dgvComplaints.Rows.Add(parts[0], parts[1], parts[2], parts[3], parts[4]);
                cboCode.Items.Add(parts[0]);
            }
            return dgvComplaints.Rows.Count;
        }

        public async Task DisconnectAsync()
        {
            if (!IsConnected)
                return;

            btnDisconnect.Enabled = false;
            try
            {
                await SendAsync("BYE|");
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                AddLine("The server did not receive the goodbye message: " + ex.Message);
            }

            CloseConnection();
            UpdateButtons(false);
            SetConnectionText("Not connected", Color.FromArgb(220, 38, 38));
            AddLine("Disconnected from the server.");
        }

        public void CloseConnection()
        {
            _cts?.Cancel();
            _tcp?.Close();
            _cts?.Dispose();
            _cts = null;
            _tcp = null;
            _stream = null;
        }

        public void CloseForLogout()
        {
            _closing = true;
            Close();
        }

        private async void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_standalone && !_closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            if (IsConnected)
            {
                e.Cancel = true;
                _closing = true;
                await DisconnectAsync();
                Close();
            }
        }

        private void BringToUser()
        {
            if (!Visible)
                Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
        }

        private void UpdateButtons(bool connected)
        {
            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            txtServer.Enabled = !connected;
            txtPort.Enabled = !connected;
            txtStudentId.Enabled = !connected;
            btnCheckStatus.Enabled = connected;
            btnListComplaints.Enabled = connected;
            btnSend.Enabled = connected;
        }

        private void SetConnectionText(string text, Color color)
        {
            lblConnection.Text = text;
            lblConnection.ForeColor = color;
        }

        private void AddLine(string text)
        {
            lstMessages.Items.Add("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
            lstMessages.TopIndex = lstMessages.Items.Count - 1;
        }

        private static void Warn(string message)
        {
            MessageBox.Show(message, "Check your input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
