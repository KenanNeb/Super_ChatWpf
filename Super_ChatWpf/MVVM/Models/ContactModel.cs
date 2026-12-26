using System.Collections.ObjectModel;
using System.Linq;
using Super_ChatWpf.Core;

namespace Super_ChatWpf.MVVM.Models
{
    public class ContactModel : ObservableObject
    {
        private bool _isOnline = true;
        private int _unread;

        public string Username { get; set; }
        public ObservableCollection<MessageModel> Messages { get; } = new ObservableCollection<MessageModel>();

        public string LastMessage => Messages.LastOrDefault()?.Text ?? "";

        public bool IsOnline
        {
            get => _isOnline;
            set { _isOnline = value; OnPropertyChanged(); }
        }

        public int Unread
        {
            get => _unread;
            set { _unread = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasUnread)); }
        }

        public bool HasUnread => Unread > 0;

        public void Add(MessageModel message)
        {
            Messages.Add(message);
            OnPropertyChanged(nameof(LastMessage));
        }
    }
}
