using System;
using System.Collections.Generic;
using System.Drawing;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChatContracts;

namespace ChatClient
{
    public class ChatClientForm : Form
    {
        private const string AllUsersOption = "Усім (груповий чат)";

        private ChannelFactory<IChatService>? _factory;
        private IChatService? _proxy;
        private string? _nickname;
        private long _lastMessageId;
        private bool _isConnected;
        private bool _isPolling;

        private readonly System.Windows.Forms.Timer _pollTimer = new();

        private TextBox _txtServerUrl = null!;
        private TextBox _txtNickname = null!;
        private Button _btnConnect = null!;
        private Label _lblStatus = null!;
        private RichTextBox _rtbChat = null!;
        private ListBox _lstUsers = null!;
        private Label _lblUsersHeader = null!;
        private ComboBox _cmbRecipient = null!;
        private TextBox _txtMessage = null!;
        private Button _btnSend = null!;

        public ChatClientForm()
        {
            InitializeUi();

            _pollTimer.Interval = 500;
            _pollTimer.Tick += async (s, e) => await PollServerAsync();

            FormClosing += (s, e) => DisconnectInternal();
        }

        private void InitializeUi()
        {
            Text = "WCF Мережевий чат — Клієнт";
            Size = new Size(860, 580);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(248, 250, 252);

            // Верхня панель підключення
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.White
            };

            topPanel.Controls.Add(new Label
            {
                Text = "Сервер:",
                Location = new Point(14, 22),
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184)
            });

            _txtServerUrl = new TextBox
            {
                Text = "http://localhost:8090/ChatService",
                Location = new Point(74, 18),
                Size = new Size(260, 26),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            topPanel.Controls.Add(new Label
            {
                Text = "Нікнейм:",
                Location = new Point(350, 22),
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184)
            });

            _txtNickname = new TextBox
            {
                PlaceholderText = "Введіть ім'я...",
                Location = new Point(420, 18),
                Size = new Size(155, 26),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _btnConnect = new Button
            {
                Text = "Підключитися",
                Location = new Point(588, 16),
                Size = new Size(130, 30),
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _btnConnect.FlatAppearance.BorderSize = 0;
            _btnConnect.Click += OnConnectToggle;

            _lblStatus = new Label
            {
                Text = "● Офлайн",
                Location = new Point(730, 22),
                AutoSize = true,
                ForeColor = Color.FromArgb(248, 113, 113),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            topPanel.Controls.AddRange(new Control[] { _txtServerUrl, _txtNickname, _btnConnect, _lblStatus });
            Controls.Add(topPanel);

            // Вікно повідомлень чату
            _rtbChat = new RichTextBox
            {
                Location = new Point(14, 76),
                Size = new Size(600, 405),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };
            Controls.Add(_rtbChat);

            // Список користувачів онлайн
            _lblUsersHeader = new Label
            {
                Text = "Користувачі онлайн (0):",
                Location = new Point(628, 76),
                Size = new Size(204, 22),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            Controls.Add(_lblUsersHeader);

            _lstUsers = new ListBox
            {
                Location = new Point(628, 100),
                Size = new Size(204, 381),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f)
            };
            _lstUsers.DoubleClick += (s, e) =>
            {
                if (_lstUsers.SelectedItem is string user && !string.Equals(user, _nickname, StringComparison.OrdinalIgnoreCase))
                {
                    SelectRecipient(user);
                    _txtMessage.Focus();
                }
            };
            Controls.Add(_lstUsers);

            // Нижня панель надсилання повідомлень
            var lblTo = new Label
            {
                Text = "Кому:",
                Location = new Point(14, 497),
                AutoSize = true,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            _cmbRecipient = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(62, 493),
                Size = new Size(185, 26),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Enabled = false
            };
            _cmbRecipient.Items.Add(AllUsersOption);
            _cmbRecipient.SelectedIndex = 0;

            _txtMessage = new TextBox
            {
                PlaceholderText = "Введіть повідомлення...",
                Location = new Point(258, 493),
                Size = new Size(452, 26),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Enabled = false
            };
            _txtMessage.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SendMessageAsync();
                }
            };

            _btnSend = new Button
            {
                Text = "Надіслати",
                Location = new Point(720, 491),
                Size = new Size(112, 30),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Enabled = false
            };
            _btnSend.FlatAppearance.BorderSize = 0;
            _btnSend.Click += async (s, e) => await SendMessageAsync();

            Controls.AddRange(new Control[] { lblTo, _cmbRecipient, _txtMessage, _btnSend });
        }

        private async void OnConnectToggle(object? sender, EventArgs e)
        {
            if (_isConnected)
            {
                DisconnectInternal();
                return;
            }

            string url = _txtServerUrl.Text.Trim();
            string nickname = _txtNickname.Text.Trim();

            if (string.IsNullOrWhiteSpace(nickname))
            {
                MessageBox.Show("Введіть ваш нікнейм перед підключенням.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _btnConnect.Enabled = false;
            try
            {
                var binding = new BasicHttpBinding();
                var endpoint = new EndpointAddress(url);
                _factory = new ChannelFactory<IChatService>(binding, endpoint);
                _proxy = _factory.CreateChannel();

                bool ok = await Task.Run(() => _proxy.Connect(nickname));
                if (!ok)
                {
                    MessageBox.Show($"Нікнейм '{nickname}' уже зайнятий або некоректний.", "Помилка підключення", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    CloseChannel();
                    return;
                }

                _nickname = nickname;
                _lastMessageId = 0;
                _isConnected = true;
                Text = $"WCF Мережевий чат — {_nickname}";

                SetConnectedUi(true);
                await PollServerAsync();
                _pollTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося підключитися до WCF-сервера:\n{ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                CloseChannel();
            }
            finally
            {
                _btnConnect.Enabled = true;
            }
        }

        private void DisconnectInternal()
        {
            if (!_isConnected)
                return;

            _pollTimer.Stop();
            try
            {
                if (_proxy != null && !string.IsNullOrEmpty(_nickname))
                    _proxy.Disconnect(_nickname);
            }
            catch
            {
                // Сервер може бути вже зупинений
            }

            CloseChannel();
            _isConnected = false;
            _nickname = null;
            Text = "WCF Мережевий чат — Клієнт";
            SetConnectedUi(false);
            _lstUsers.Items.Clear();
            _lblUsersHeader.Text = "Користувачі онлайн (0):";
        }

        private void CloseChannel()
        {
            try
            {
                if (_proxy is IClientChannel channel)
                {
                    if (channel.State == CommunicationState.Faulted)
                        channel.Abort();
                    else
                        channel.Close();
                }
                _factory?.Close();
            }
            catch
            {
                _factory?.Abort();
            }
            finally
            {
                _proxy = null;
                _factory = null;
            }
        }

        private void SetConnectedUi(bool connected)
        {
            _txtServerUrl.Enabled = !connected;
            _txtNickname.Enabled = !connected;
            _cmbRecipient.Enabled = connected;
            _txtMessage.Enabled = connected;
            _btnSend.Enabled = connected;

            _btnConnect.Text = connected ? "Відключитися" : "Підключитися";
            _btnConnect.BackColor = connected ? Color.FromArgb(220, 38, 38) : Color.FromArgb(22, 163, 74);
            _lblStatus.Text = connected ? "● Онлайн" : "● Офлайн";
            _lblStatus.ForeColor = connected ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113);
        }

        private async Task PollServerAsync()
        {
            if (!_isConnected || _proxy == null || string.IsNullOrEmpty(_nickname) || _isPolling)
                return;

            _isPolling = true;
            try
            {
                var proxy = _proxy;
                string nick = _nickname;
                long lastId = _lastMessageId;

                var (messages, users) = await Task.Run(() =>
                {
                    var msgs = proxy.GetMessages(nick, lastId);
                    var online = proxy.GetOnlineUsers();
                    return (msgs, online);
                });

                foreach (var msg in messages)
                {
                    AppendMessage(msg);
                    if (msg.Id > _lastMessageId)
                        _lastMessageId = msg.Id;
                }

                UpdateOnlineUsers(users);
            }
            catch
            {
                // Тимчасова помилка зв'язку або сервер зупинено
            }
            finally
            {
                _isPolling = false;
            }
        }

        private async Task SendMessageAsync()
        {
            if (!_isConnected || _proxy == null || string.IsNullOrEmpty(_nickname))
                return;

            string text = _txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(text))
                return;

            string selected = _cmbRecipient.SelectedItem?.ToString() ?? AllUsersOption;
            _txtMessage.Clear();

            try
            {
                var proxy = _proxy;
                string senderName = _nickname;

                if (selected == AllUsersOption)
                {
                    await Task.Run(() => proxy.SendGroupMessage(senderName, text));
                }
                else
                {
                    bool sent = await Task.Run(() => proxy.SendPrivateMessage(senderName, selected, text));
                    if (!sent)
                    {
                        MessageBox.Show($"Користувач '{selected}' зараз офлайн.", "Особисте повідомлення", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                await PollServerAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка відправлення повідомлення:\n{ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AppendMessage(ChatMessage msg)
        {
            string time = msg.Timestamp.ToString("HH:mm:ss");
            _rtbChat.SelectionStart = _rtbChat.TextLength;
            _rtbChat.SelectionLength = 0;

            if (msg.IsSystem)
            {
                _rtbChat.SelectionColor = Color.Gray;
                _rtbChat.SelectionFont = new Font("Segoe UI", 9.5f, FontStyle.Italic);
                _rtbChat.AppendText($"[{time}] *** {msg.Text}\n");
            }
            else if (msg.IsPrivate)
            {
                _rtbChat.SelectionColor = Color.FromArgb(126, 34, 206);
                _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Bold);
                _rtbChat.AppendText($"[{time}] [Особисте: {msg.Sender} → {msg.Recipient}]: ");
                _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Regular);
                _rtbChat.AppendText($"{msg.Text}\n");
            }
            else
            {
                bool isMe = string.Equals(msg.Sender, _nickname, StringComparison.OrdinalIgnoreCase);
                _rtbChat.SelectionColor = isMe ? Color.FromArgb(29, 78, 216) : Color.FromArgb(15, 23, 42);
                _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Bold);
                _rtbChat.AppendText($"[{time}] {msg.Sender}: ");
                _rtbChat.SelectionColor = Color.FromArgb(30, 41, 59);
                _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Regular);
                _rtbChat.AppendText($"{msg.Text}\n");
            }

            _rtbChat.ScrollToCaret();
        }

        private void UpdateOnlineUsers(List<string> users)
        {
            _lblUsersHeader.Text = $"Користувачі онлайн ({users.Count}):";

            bool listChanged = _lstUsers.Items.Count != users.Count;
            if (!listChanged)
            {
                for (int i = 0; i < users.Count; i++)
                {
                    if (!string.Equals(_lstUsers.Items[i]?.ToString(), users[i], StringComparison.Ordinal))
                    {
                        listChanged = true;
                        break;
                    }
                }
            }

            if (!listChanged)
                return;

            string? currentRecipient = _cmbRecipient.SelectedItem?.ToString();

            _lstUsers.BeginUpdate();
            _lstUsers.Items.Clear();
            foreach (var u in users)
                _lstUsers.Items.Add(u);
            _lstUsers.EndUpdate();

            _cmbRecipient.BeginUpdate();
            _cmbRecipient.Items.Clear();
            _cmbRecipient.Items.Add(AllUsersOption);
            foreach (var u in users)
            {
                if (!string.Equals(u, _nickname, StringComparison.OrdinalIgnoreCase))
                    _cmbRecipient.Items.Add(u);
            }
            _cmbRecipient.EndUpdate();

            if (!string.IsNullOrEmpty(currentRecipient) && _cmbRecipient.Items.Contains(currentRecipient))
                _cmbRecipient.SelectedItem = currentRecipient;
            else
                _cmbRecipient.SelectedIndex = 0;
        }

        private void SelectRecipient(string user)
        {
            if (_cmbRecipient.Items.Contains(user))
                _cmbRecipient.SelectedItem = user;
        }
    }
}
