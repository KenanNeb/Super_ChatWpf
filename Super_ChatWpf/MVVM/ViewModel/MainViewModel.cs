using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Super_ChatWpf.Core;
using Super_ChatWpf.MVVM.Models;

namespace Super_ChatWpf.MVVM.ViewModel
{
    public class MainViewModel : ObservableObject, IDisposable
    {
        private ChatServer _server;
        private ChatClient _client;
        private ContactModel _selectedContact;
        private string _username = Environment.UserName;
        private string _serverAddress = "127.0.0.1";
        private string _message = "";
        private string _status = "";
        private bool _isConnected;
        private bool _isBusy;

        public MainViewModel()
        {
            HostCommand = new RelayCommand(async _ => await ConnectAsync(true), _ => CanConnect);
            JoinCommand = new RelayCommand(async _ => await ConnectAsync(false), _ => CanConnect && !string.IsNullOrWhiteSpace(ServerAddress));
            SendCommand = new RelayCommand(async _ => await SendAsync(), _ => CanSend);
        }

        public ObservableCollection<ContactModel> Contacts { get; } = new ObservableCollection<ContactModel>();

        public RelayCommand HostCommand { get; }
        public RelayCommand JoinCommand { get; }
        public RelayCommand SendCommand { get; }

        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); }
        }

        public string ServerAddress
        {
            get => _serverAddress;
            set { _serverAddress = value; OnPropertyChanged(); }
        }

        public string Message
        {
            get => _message;
            set { _message = value; OnPropertyChanged(); }
        }

        /// <summary>Qoşulma pəncərəsində və kontaktların altında görünən yazı.</summary>
        public string Status
        {
            get => _status;
            private set { _status = value; OnPropertyChanged(); }
        }

        public bool IsConnected
        {
            get => _isConnected;
            private set { _isConnected = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsDisconnected)); }
        }

        public bool IsDisconnected => !IsConnected;

        public ContactModel SelectedContact
        {
            get => _selectedContact;
            set
            {
                _selectedContact = value;
                if (value != null)
                    value.Unread = 0;
                OnPropertyChanged();
            }
        }

        private bool CanConnect => !_isBusy && !IsConnected && !string.IsNullOrWhiteSpace(Username);
        private bool CanSend => IsConnected && SelectedContact != null && SelectedContact.IsOnline && !string.IsNullOrWhiteSpace(Message);

        private async Task ConnectAsync(bool host)
        {
            _isBusy = true;
            Status = "Connecting...";
            var client = new ChatClient();
            try
            {
                if (host)
                {
                    _server = new ChatServer();
                    _server.Start();
                }

                await client.ConnectAsync(host ? "127.0.0.1" : ServerAddress.Trim(), ChatServer.DefaultPort, Username.Trim());
            }
            catch (Exception ex)
            {
                client.Dispose();
                StopServer();
                Status = ex.Message;
                return;
            }
            finally
            {
                _isBusy = false;
            }

            _client = client;
            _client.UsersChanged += OnUsersChanged;
            _client.MessageReceived += OnMessageReceived;
            _client.Disconnected += OnDisconnected;
            Username = _client.Name;
            Contacts.Clear();
            Status = host ? $"{Username} (host)" : Username;
            IsConnected = true;
            await _client.ListenAsync();
        }

        private async Task SendAsync()
        {
            var contact = SelectedContact;
            string text = Message.Trim();
            Message = "";
            try
            {
                await _client.SendAsync(contact.Username, text);
                contact.Add(new MessageModel { Username = Username, Text = text, IsMine = true });
            }
            catch (Exception ex) when (ChatConnection.IsConnectionError(ex))
            {
                Message = text;
                OnDisconnected();
            }
        }

        private void OnUsersChanged(string[] names)
        {
            foreach (var contact in Contacts)
                contact.IsOnline = names.Contains(contact.Username, StringComparer.OrdinalIgnoreCase);

            foreach (string name in names)
                if (!string.Equals(name, Username, StringComparison.OrdinalIgnoreCase))
                    FindOrAdd(name);

            if (SelectedContact == null)
                SelectedContact = Contacts.FirstOrDefault();
        }

        private void OnMessageReceived(string from, string text)
        {
            var contact = FindOrAdd(from);
            contact.Add(new MessageModel { Username = from, Text = text });
            if (contact != SelectedContact)
                contact.Unread++;
        }

        private ContactModel FindOrAdd(string name)
        {
            var contact = Contacts.FirstOrDefault(c => string.Equals(c.Username, name, StringComparison.OrdinalIgnoreCase));
            if (contact == null)
            {
                contact = new ContactModel { Username = name };
                Contacts.Add(contact);
            }
            return contact;
        }

        private void OnDisconnected()
        {
            _client?.Dispose();
            _client = null;
            StopServer();
            IsConnected = false;
            Status = "Disconnected from the server";
        }

        private void StopServer()
        {
            _server?.Dispose();
            _server = null;
        }

        public void Dispose()
        {
            _client?.Dispose();
            StopServer();
        }
    }
}
