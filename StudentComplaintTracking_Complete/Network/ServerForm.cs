using System.Net;
using System.Net.Sockets;

namespace StudentComplaintTracking.Network
{
    public partial class ServerForm : Form
    {
        private readonly ComplaintServer _server = ComplaintServer.Instance;
        private readonly bool _standalone;
        private bool _closing;

        public ServerForm(bool standalone = false)
        {
            _standalone = standalone;
            InitializeComponent();
            cboAddress.SelectedIndex = 0;
            lblIpInfo.Text = "This computer: " + GetLocalAddresses() + "   (clients on the same computer use 127.0.0.1)";

            _server.Log += Server_Log;
            _server.ClientsChanged += Server_ClientsChanged;
            _server.RunningChanged += Server_RunningChanged;
            FormClosed += (s, e) =>
            {
                _server.Log -= Server_Log;
                _server.ClientsChanged -= Server_ClientsChanged;
                _server.RunningChanged -= Server_RunningChanged;
            };

            UpdateButtons(_server.IsRunning);
            RefreshClients();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_server.IsRunning)
            {
                MessageBox.Show("The server is already running.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!NetHelper.TryParsePort(txtPort.Text, out int port))
            {
                MessageBox.Show("Please enter a valid port number (1 - 65535).", "Invalid port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPort.Focus();
                return;
            }

            IPAddress address = cboAddress.SelectedIndex == 1 ? IPAddress.Loopback : IPAddress.Any;

            try
            {
                _server.Start(address, port);
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                AddLog("Failed to start: port " + port + " is already in use.");
                MessageBox.Show("Port " + port + " is already in use. Choose another port or stop the other program.",
                    "Port in use", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (SocketException ex)
            {
                AddLog("Failed to start: " + ex.Message);
                MessageBox.Show("The server could not start: " + ex.Message, "Network error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnStop_Click(object sender, EventArgs e)
        {
            btnStop.Enabled = false;
            lblStatus.Text = "Stopping...";
            await _server.StopAsync();
        }

        private async void btnBroadcast_Click(object sender, EventArgs e)
        {
            string text = txtMessage.Text.Trim();
            if (text == "")
            {
                MessageBox.Show("Please write the announcement first.", "Empty message", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnBroadcast.Enabled = false;
            int count = await _server.BroadcastAsync(text);
            btnBroadcast.Enabled = _server.IsRunning;

            if (count == 0)
                MessageBox.Show("No student is connected right now.", "Broadcast", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                txtMessage.Clear();
        }

        private async void btnSendSelected_Click(object sender, EventArgs e)
        {
            if (dgvClients.CurrentRow == null)
            {
                MessageBox.Show("Please select a connected client first.", "No client selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string text = txtMessage.Text.Trim();
            if (text == "")
            {
                MessageBox.Show("Please write the message first.", "Empty message", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int clientId = Convert.ToInt32(dgvClients.CurrentRow.Cells[colId.Index].Value);
            btnSendSelected.Enabled = false;
            bool sent = await _server.SendToClientAsync(clientId, text);
            btnSendSelected.Enabled = _server.IsRunning;

            if (sent)
                txtMessage.Clear();
            else
                MessageBox.Show("The message could not be sent. The client may have disconnected.", "Not sent", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            lstLog.Items.Clear();
        }

        private void Server_Log(string text)
        {
            AddLog(text);
        }

        private void Server_ClientsChanged()
        {
            RefreshClients();
        }

        private void Server_RunningChanged(bool running)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => Server_RunningChanged(running)));
                return;
            }

            UpdateButtons(running);
            RefreshClients();
        }

        private void AddLog(string text)
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => AddLog(text)));
                return;
            }

            lstLog.Items.Add(text);
            lstLog.TopIndex = lstLog.Items.Count - 1;
            var stats = _server.GetStats();
            lblStats.Text = "Messages received: " + stats.Received + "   |   Messages sent: " + stats.Sent;
        }

        private void RefreshClients()
        {
            if (IsDisposed || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(RefreshClients));
                return;
            }

            int? selectedId = dgvClients.CurrentRow == null ? null : Convert.ToInt32(dgvClients.CurrentRow.Cells[colId.Index].Value);

            List<ConnectedClient> clients = _server.GetClients();
            dgvClients.Rows.Clear();
            foreach (ConnectedClient client in clients)
            {
                int row = dgvClients.Rows.Add(client.Id, client.StudentId, client.StudentName, client.EndPoint,
                    client.ConnectedAt.ToString("HH:mm:ss"), client.MessageCount);
                if (client.Id == selectedId)
                    dgvClients.CurrentCell = dgvClients.Rows[row].Cells[0];
            }

            grpClients.Text = "Connected Clients (" + clients.Count + ")";
        }

        private void UpdateButtons(bool running)
        {
            btnStart.Enabled = !running;
            btnStop.Enabled = running;
            btnBroadcast.Enabled = running;
            btnSendSelected.Enabled = running;
            txtPort.Enabled = !running;
            cboAddress.Enabled = !running;
            lblStatus.Text = running ? "Running on port " + _server.Port : "Stopped";
            lblStatus.ForeColor = running ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        }

        private static string GetLocalAddresses()
        {
            try
            {
                var addresses = Dns.GetHostAddresses(Dns.GetHostName())
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.ToString());
                return Dns.GetHostName() + " - " + string.Join(", ", addresses);
            }
            catch (SocketException)
            {
                return "127.0.0.1";
            }
        }

        public void CloseAndStop()
        {
            _closing = true;
            Close();
        }

        private async void ServerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_standalone && !_closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            if (_server.IsRunning)
            {
                e.Cancel = true;
                _closing = true;
                await _server.StopAsync();
                Close();
            }
        }
    }
}
