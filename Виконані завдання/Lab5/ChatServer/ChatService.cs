using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ChatContracts;
using CoreWCF;

namespace ChatServer
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public class ChatService : IChatService
    {
        private readonly object _sync = new();
        private readonly HashSet<string> _onlineUsers = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<ChatMessage> _messages = new();
        private long _nextId = 0;

        public bool Connect(string nickname)
        {
            if (string.IsNullOrWhiteSpace(nickname))
                return false;

            string cleanName = nickname.Trim();
            lock (_sync)
            {
                if (_onlineUsers.Contains(cleanName))
                    return false;

                _onlineUsers.Add(cleanName);
                AddSystemMessage($"Користувач {cleanName} приєднався до чату.");
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] + Підключився: {cleanName} (онлайн: {_onlineUsers.Count})");
                return true;
            }
        }

        public void Disconnect(string nickname)
        {
            if (string.IsNullOrWhiteSpace(nickname))
                return;

            string cleanName = nickname.Trim();
            lock (_sync)
            {
                if (_onlineUsers.Remove(cleanName))
                {
                    AddSystemMessage($"Користувач {cleanName} покинув чат.");
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] - Відключився: {cleanName} (онлайн: {_onlineUsers.Count})");
                }
            }
        }

        public List<string> GetOnlineUsers()
        {
            lock (_sync)
            {
                return _onlineUsers.OrderBy(u => u, StringComparer.OrdinalIgnoreCase).ToList();
            }
        }

        public void SendGroupMessage(string sender, string text)
        {
            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(text))
                return;

            lock (_sync)
            {
                var msg = new ChatMessage
                {
                    Id = Interlocked.Increment(ref _nextId),
                    Sender = sender.Trim(),
                    Recipient = null,
                    Text = text.Trim(),
                    Timestamp = DateTime.Now,
                    IsPrivate = false,
                    IsSystem = false
                };
                _messages.Add(msg);
                Console.WriteLine($"[{msg.Timestamp:HH:mm:ss}] [Груповий] {msg.Sender}: {msg.Text}");
            }
        }

        public bool SendPrivateMessage(string sender, string recipient, string text)
        {
            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(text))
                return false;

            lock (_sync)
            {
                string? actualRecipient = _onlineUsers.FirstOrDefault(
                    u => string.Equals(u, recipient.Trim(), StringComparison.OrdinalIgnoreCase));

                if (actualRecipient == null)
                    return false;

                var msg = new ChatMessage
                {
                    Id = Interlocked.Increment(ref _nextId),
                    Sender = sender.Trim(),
                    Recipient = actualRecipient,
                    Text = text.Trim(),
                    Timestamp = DateTime.Now,
                    IsPrivate = true,
                    IsSystem = false
                };
                _messages.Add(msg);
                Console.WriteLine($"[{msg.Timestamp:HH:mm:ss}] [Особисте] {msg.Sender} -> {msg.Recipient}: {msg.Text}");
                return true;
            }
        }

        public List<ChatMessage> GetMessages(string nickname, long lastMessageId)
        {
            string cleanName = (nickname ?? "").Trim();
            lock (_sync)
            {
                return _messages
                    .Where(m => m.Id > lastMessageId &&
                                (!m.IsPrivate ||
                                 string.Equals(m.Sender, cleanName, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(m.Recipient, cleanName, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }
        }

        private void AddSystemMessage(string text)
        {
            _messages.Add(new ChatMessage
            {
                Id = Interlocked.Increment(ref _nextId),
                Sender = "Сервер",
                Recipient = null,
                Text = text,
                Timestamp = DateTime.Now,
                IsPrivate = false,
                IsSystem = true
            });
        }
    }
}
