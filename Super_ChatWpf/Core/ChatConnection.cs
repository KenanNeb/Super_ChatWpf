using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Super_ChatWpf.Core
{
    /// <summary>Bir TCP bağlantısı. Eyni anda yalnız bir paket yazılmasına cavabdehdir.</summary>
    public class ChatConnection : IDisposable
    {
        private readonly TcpClient _client;
        private readonly NetworkStream _stream;
        private readonly SemaphoreSlim _writeLock = new SemaphoreSlim(1, 1);

        public ChatConnection(TcpClient client)
        {
            _client = client;
            _client.NoDelay = true;
            _stream = client.GetStream();
        }

        public Task<ChatPacket> ReadAsync(CancellationToken token = default) => ChatPacket.ReadAsync(_stream, token);

        public async Task SendAsync(ChatPacket packet)
        {
            await _writeLock.WaitAsync();
            try
            {
                await packet.WriteAsync(_stream);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public void Dispose() => _client.Close();

        /// <summary>Bağlantının qırılması zamanı gözlənilən xətalardırmı.</summary>
        public static bool IsConnectionError(Exception ex)
            => ex is IOException || ex is SocketException || ex is ObjectDisposedException
               || ex is OperationCanceledException || ex is System.Text.Json.JsonException;
    }
}
