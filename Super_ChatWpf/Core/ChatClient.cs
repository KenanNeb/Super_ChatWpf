using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Super_ChatWpf.Core
{
    /// <summary>Serverə qoşulan tərəf.</summary>
    public class ChatClient : IDisposable
    {
        private ChatConnection _connection;
        private bool _closed;

        /// <summary>Serverin verdiyi ad.</summary>
        public string Name { get; private set; }

        public event Action<string[]> UsersChanged;
        public event Action<string, string> MessageReceived; // kimdən, mətn
        public event Action Disconnected;

        public async Task ConnectAsync(string host, int port, string name)
        {
            var client = new TcpClient();
            try
            {
                var connecting = client.ConnectAsync(host, port);
                if (await Task.WhenAny(connecting, Task.Delay(5000)) != connecting)
                    throw new TimeoutException("Server cavab vermir.");
                await connecting;

                _connection = new ChatConnection(client);
                await _connection.SendAsync(new ChatPacket { Type = ChatPacket.Hello, From = name });

                var welcome = await _connection.ReadAsync();
                if (welcome == null || welcome.Type != ChatPacket.Welcome)
                    throw new System.IO.IOException("Server qoşulmanı qəbul etmədi.");
                Name = welcome.To;
            }
            catch
            {
                client.Close();
                throw;
            }
        }

        /// <summary>Bağlantı bağlanana qədər gələnləri oxuyur. Hadisələrə qoşulandan sonra çağırılmalıdır.</summary>
        public async Task ListenAsync()
        {
            try
            {
                ChatPacket packet;
                while ((packet = await _connection.ReadAsync()) != null)
                {
                    if (packet.Type == ChatPacket.Users)
                        UsersChanged?.Invoke(packet.Names ?? Array.Empty<string>());
                    else if (packet.Type == ChatPacket.Message)
                        MessageReceived?.Invoke(packet.From, packet.Text);
                }
            }
            catch (Exception ex) when (ChatConnection.IsConnectionError(ex))
            {
                // Bağlantı qırılıb
            }
            if (!_closed)
                Disconnected?.Invoke();
        }

        public Task SendAsync(string to, string text)
            => _connection.SendAsync(new ChatPacket { Type = ChatPacket.Message, To = to, Text = text });

        public void Dispose()
        {
            _closed = true;
            _connection?.Dispose();
        }
    }
}
