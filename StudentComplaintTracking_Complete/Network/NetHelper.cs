using System.Net.Sockets;
using System.Text;

namespace StudentComplaintTracking.Network
{
    public static class NetHelper
    {
        public const int DefaultPort = 5050;
        public const int MaxMessageLength = 1_000_000;

        public static async Task SendAsync(NetworkStream stream, string message, CancellationToken token)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            byte[] length = BitConverter.GetBytes(data.Length);
            await stream.WriteAsync(length, 0, length.Length, token);
            await stream.WriteAsync(data, 0, data.Length, token);
        }

        public static async Task<string?> ReceiveAsync(NetworkStream stream, CancellationToken token)
        {
            byte[]? lengthBytes = await ReadBytesAsync(stream, 4, token);
            if (lengthBytes == null)
                return null;

            int length = BitConverter.ToInt32(lengthBytes, 0);
            if (length < 0 || length > MaxMessageLength)
                throw new IOException("Invalid message length received.");

            byte[]? data = await ReadBytesAsync(stream, length, token);
            if (data == null)
                return null;

            return Encoding.UTF8.GetString(data);
        }

        private static async Task<byte[]?> ReadBytesAsync(NetworkStream stream, int count, CancellationToken token)
        {
            byte[] buffer = new byte[count];
            int total = 0;
            while (total < count)
            {
                int read = await stream.ReadAsync(buffer, total, count - total, token);
                if (read == 0)
                    return null;
                total += read;
            }
            return buffer;
        }

        public static (string Type, string Data) Split(string message)
        {
            int index = message.IndexOf('|');
            if (index < 0)
                return (message, "");
            return (message.Substring(0, index), message.Substring(index + 1));
        }

        public static bool TryParsePort(string text, out int port)
        {
            return int.TryParse(text.Trim(), out port) && port >= 1 && port <= 65535;
        }
    }
}
