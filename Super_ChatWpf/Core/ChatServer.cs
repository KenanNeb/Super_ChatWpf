using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Super_ChatWpf.Core
{
    /// <summary>
    /// Çat serveri: kimin qoşulduğunu bilir və mesajı lazım olan istifadəçiyə ötürür.
    /// Mesajları saxlamır və şifrələmir, ona görə yalnız ev və ya sinif şəbəkəsi üçündür.
    /// </summary>
    public class ChatServer : IDisposable
    {
        public const int DefaultPort = 5050;
        private const int MaxUsers = 50;
        private const int MaxNameLength = 30;
        private const int MaxTextLength = 2000;

        private readonly TcpListener _listener;
        private readonly Dictionary<string, ChatConnection> _users = new Dictionary<string, ChatConnection>(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new object();
        private bool _stopped;

        public ChatServer(int port = DefaultPort)
        {
            _listener = new TcpListener(IPAddress.Any, port);
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public void Start()
        {
            _listener.Start();
            _ = AcceptLoopAsync();
        }

        private async Task AcceptLoopAsync()
        {
            while (!_stopped)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync();
                }
                catch (Exception ex) when (ChatConnection.IsConnectionError(ex) || ex is InvalidOperationException)
                {
                    if (_stopped)
                        return;
                    continue;
                }
                _ = ServeAsync(client);
            }
        }

        private async Task ServeAsync(TcpClient client)
        {
            ChatConnection connection = null;
            string name = null;
            try
            {
                connection = new ChatConnection(client);

                ChatPacket hello;
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                using (timeout.Token.Register(connection.Dispose))
                    hello = await connection.ReadAsync();
                if (hello == null || hello.Type != ChatPacket.Hello)
                    return;

                name = Register(hello.From, connection);
                if (name == null)
                    return;

                await connection.SendAsync(new ChatPacket { Type = ChatPacket.Welcome, To = name });
                await BroadcastUsersAsync();

                ChatPacket packet;
                while ((packet = await connection.ReadAsync()) != null)
                {
                    if (packet.Type == ChatPacket.Message)
                        await DeliverAsync(name, packet);
                }
            }
            catch (Exception ex) when (ChatConnection.IsConnectionError(ex))
            {
                // İstifadəçi çıxıb və ya səhv məlumat göndərib
            }
            finally
            {
                connection?.Dispose();
                client.Close();
                if (name != null)
                {
                    lock (_lock)
                        _users.Remove(name);
                    if (!_stopped)
                        await BroadcastUsersAsync();
                }
            }
        }

        /// <summary>Adı qeyd edir. Ad tutulubsa, sonuna nömrə əlavə olunur.</summary>
        private string Register(string wanted, ChatConnection connection)
        {
            wanted = (wanted ?? "").Trim();
            if (wanted.Length == 0)
                wanted = "User";
            if (wanted.Length > MaxNameLength)
                wanted = wanted.Substring(0, MaxNameLength);

            lock (_lock)
            {
                if (_stopped || _users.Count >= MaxUsers)
                    return null;

                string name = wanted;
                for (int i = 2; _users.ContainsKey(name); i++)
                    name = $"{wanted} ({i})";
                _users.Add(name, connection);
                return name;
            }
        }

        private async Task DeliverAsync(string from, ChatPacket packet)
        {
            string text = (packet.Text ?? "").Trim();
            if (text.Length == 0 || packet.To == null)
                return;
            if (text.Length > MaxTextLength)
                text = text.Substring(0, MaxTextLength);

            ChatConnection receiver;
            lock (_lock)
                _users.TryGetValue(packet.To, out receiver);

            // Göndərənin adını həmişə server yazır, başqasının adından yazmaq olmur
            if (receiver != null)
                await TrySendAsync(receiver, new ChatPacket { Type = ChatPacket.Message, From = from, To = packet.To, Text = text });
        }

        private async Task BroadcastUsersAsync()
        {
            ChatConnection[] connections;
            string[] names;
            lock (_lock)
            {
                connections = _users.Values.ToArray();
                names = _users.Keys.ToArray();
            }
            var packet = new ChatPacket { Type = ChatPacket.Users, Names = names };
            await Task.WhenAll(connections.Select(c => TrySendAsync(c, packet)));
        }

        private static async Task TrySendAsync(ChatConnection connection, ChatPacket packet)
        {
            try
            {
                await connection.SendAsync(packet);
            }
            catch (Exception ex) when (ChatConnection.IsConnectionError(ex))
            {
                connection.Dispose();
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _stopped = true;
                foreach (var connection in _users.Values)
                    connection.Dispose();
            }
            _listener.Stop();
        }
    }
}
