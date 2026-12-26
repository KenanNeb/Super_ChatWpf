using System;

namespace Super_ChatWpf.MVVM.Models
{
    public class MessageModel
    {
        public string Username { get; set; }
        public string Text { get; set; }
        public DateTime Time { get; set; } = DateTime.Now;
        public bool IsMine { get; set; }
        public string TimeText => Time.ToString("HH:mm");
    }
}
