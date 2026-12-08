using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using StudentComplaintTracking.Data;

namespace StudentComplaintTracking.Network
{
    public class ConnectedClient
    {
        public int Id { get; set; }
        public TcpClient Tcp { get; set; } = null!;
        public NetworkStream Stream { get; set; } = null!;
        public string EndPoint { get; set; } = "";
        public DateTime ConnectedAt { get; set; } = DateTime.Now;
        public string StudentId { get; set; } = "";
        public string StudentName { get; set; } = "";
        public int MessageCount { get; set; }
        public SemaphoreSlim WriteLock { get; } = new SemaphoreSlim(1, 1);

        public string DisplayName => StudentId == "" ? "Client #" + Id : StudentName + " (" + StudentId + ")";
    }

    public class ComplaintServer
    {
        public static ComplaintServer Instance { get; } = new ComplaintServer();

        private readonly object _clientsLock = new object();
        private readonly List<ConnectedClient> _clients = new List<ConnectedClient>();
        private readonly object _statsLock = new object();
        private int _messagesReceived;
        private int _messagesSent;
        private int _nextClientId;
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;

        public event Action<string>? Log;
        public event Action? ClientsChanged;
        public event Action<bool>? RunningChanged;

        public bool IsRunning => _listener != null;
        public int Port { get; private set; }

        public void Start(IPAddress address, int port)
        {
            if (IsRunning)
                throw new InvalidOperationException("The server is already running.");

            var listener = new TcpListener(address, port);
            try
            {
                listener.Start();
            }
            catch
            {
                listener.Stop();
                throw;
            }

            _listener = listener;
            _cts = new CancellationTokenSource();
            Port = port;

            WriteLog("Server started on " + address + ":" + port);
            WriteLog("Server listening, waiting for clients...");
            RunningChanged?.Invoke(true);

            CancellationToken token = _cts.Token;
            Task.Run(() => AcceptClientsAsync(listener, token));
        }

        private async Task AcceptClientsAsync(TcpListener listener, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    TcpClient tcp = await listener.AcceptTcpClientAsync(token);
                    var client = new ConnectedClient
                    {
                        Id = Interlocked.Increment(ref _nextClientId),
                        Tcp = tcp,
                        Stream = tcp.GetStream(),
                        EndPoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown"
                    };

                    lock (_clientsLock)
                    {
                        _clients.Add(client);
                    }

                    WriteLog("Client #" + client.Id + " connected from " + client.EndPoint);
                    ClientsChanged?.Invoke();

                    _ = Task.Run(() => HandleClientAsync(client, token));
                }
            }
            catch (OperationCanceledException)
            {
                WriteLog("Stopped accepting new clients.");
            }
            catch (ObjectDisposedException)
            {
                WriteLog("Stopped accepting new clients.");
            }
            catch (SocketException ex)
            {
                WriteLog("Network error while accepting clients: " + ex.Message);
            }
        }

        private async Task HandleClientAsync(ConnectedClient client, CancellationToken token)
        {
            string reason = "disconnected";
            try
            {
                while (!token.IsCancellationRequested)
                {
                    string? message = await NetHelper.ReceiveAsync(client.Stream, token);
                    if (message == null)
                        break;

                    lock (_statsLock)
                    {
                        _messagesReceived++;
                    }
                    lock (_clientsLock)
                    {
                        client.MessageCount++;
                    }

                    WriteLog("Received from " + client.DisplayName + ": " + message);

                    string reply = await ProcessMessageAsync(client, message);
                    if (reply == "")
                        break;

                    await SendAsync(client, reply);
                }
            }
            catch (OperationCanceledException)
            {
                reason = "disconnected (server stopped)";
            }
            catch (IOException ex)
            {
                reason = "lost connection (" + ex.Message + ")";
            }
            catch (SocketException ex)
            {
                reason = "lost connection (" + ex.Message + ")";
            }
            catch (ObjectDisposedException)
            {
                reason = "connection closed";
            }
            catch (Exception ex)
            {
                reason = "was disconnected because of an error (" + ex.Message + ")";
            }
            finally
            {
                lock (_clientsLock)
                {
                    _clients.Remove(client);
                }
                client.Tcp.Close();
                WriteLog(client.DisplayName + " " + reason + ".");
                ClientsChanged?.Invoke();
            }
        }

        private async Task<string> ProcessMessageAsync(ConnectedClient client, string message)
        {
            var (type, data) = NetHelper.Split(message);
            data = data.Trim();

            if (type == "BYE")
                return "";

            try
            {
                if (type == "HELLO")
                {
                    if (!Regex.IsMatch(data, "^[A-Za-z0-9]{1,20}$"))
                        return "ERROR|Invalid student ID.";

                    string? name = await ComplaintQueries.GetStudentNameAsync(data);
                    if (name == null)
                        return "ERROR|Student ID " + data + " was not found.";

                    lock (_clientsLock)
                    {
                        client.StudentId = data;
                        client.StudentName = name;
                    }
                    ClientsChanged?.Invoke();
                    return "WELCOME|" + name;
                }

                if (client.StudentId == "")
                    return "ERROR|Please identify yourself with your student ID first.";

                switch (type)
                {
                    case "STATUS":
                        string? status = await ComplaintQueries.GetStatusTextAsync(client.StudentId, data.ToUpperInvariant());
                        return status == null
                            ? "ERROR|Complaint " + data + " was not found in your complaints."
                            : "STATUS|" + status;

                    case "LIST":
                        return "LIST|" + await ComplaintQueries.GetListTextAsync(client.StudentId);

                    case "MSG":
                        if (data == "")
                            return "ERROR|Empty messages are not accepted.";
                        return "ACK|Your message was received by the help desk at " + DateTime.Now.ToString("HH:mm:ss") + ".";

                    default:
                        return "ERROR|Unknown request: " + type;
                }
            }
            catch (SqlException ex)
            {
                WriteLog("Database error: " + ex.Message);
                return "ERROR|The server could not read the database. Please try again later.";
            }
        }

        private async Task SendAsync(ConnectedClient client, string message)
        {
            await client.WriteLock.WaitAsync();
            try
            {
                await NetHelper.SendAsync(client.Stream, message, CancellationToken.None);
            }
            finally
            {
                client.WriteLock.Release();
            }

            lock (_statsLock)
            {
                _messagesSent++;
            }
        }

        private async Task<bool> TrySendAsync(ConnectedClient client, string message)
        {
            try
            {
                await SendAsync(client, message);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException)
            {
                WriteLog("Could not send to " + client.DisplayName + ": " + ex.Message);
                return false;
            }
        }

        public List<ConnectedClient> GetClients()
        {
            lock (_clientsLock)
            {
                return _clients.ToList();
            }
        }

        public (int Received, int Sent) GetStats()
        {
            lock (_statsLock)
            {
                return (_messagesReceived, _messagesSent);
            }
        }

        public async Task<int> BroadcastAsync(string text)
        {
            List<ConnectedClient> targets = GetClients().Where(c => c.StudentId != "").ToList();
            bool[] results = await Task.WhenAll(targets.Select(c => TrySendAsync(c, "BROADCAST|" + text)));
            int delivered = results.Count(r => r);
            WriteLog("Broadcast sent to " + delivered + " client(s): " + text);
            return delivered;
        }

        public async Task<bool> SendToClientAsync(int clientId, string text)
        {
            ConnectedClient? client = GetClients().FirstOrDefault(c => c.Id == clientId);
            if (client == null)
                return false;

            bool ok = await TrySendAsync(client, "ADMIN|" + text);
            if (ok)
                WriteLog("Message sent to " + client.DisplayName + ": " + text);
            return ok;
        }

        public async Task<int> NotifyStudentAsync(string studentId, string text)
        {
            if (!IsRunning)
                return 0;

            List<ConnectedClient> targets = GetClients().Where(c => c.StudentId == studentId).ToList();
            bool[] results = await Task.WhenAll(targets.Select(c => TrySendAsync(c, "NOTIFY|" + text)));
            int delivered = results.Count(r => r);
            if (delivered > 0)
                WriteLog("Status notification sent to " + studentId + ": " + text);
            return delivered;
        }

        public async Task StopAsync()
        {
            if (_listener == null)
                return;

            List<ConnectedClient> clients = GetClients();
            await Task.WhenAll(clients.Select(c => TrySendAsync(c, "SHUTDOWN|The help desk server was stopped.")));
            Stop();
        }

        public void Stop()
        {
            if (_listener == null)
                return;

            _cts?.Cancel();
            _listener.Stop();
            _listener = null;

            foreach (ConnectedClient client in GetClients())
                client.Tcp.Close();

            _cts?.Dispose();
            _cts = null;

            WriteLog("Server stopped.");
            RunningChanged?.Invoke(false);
        }

        private void WriteLog(string text)
        {
            Log?.Invoke("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
        }
    }
}
