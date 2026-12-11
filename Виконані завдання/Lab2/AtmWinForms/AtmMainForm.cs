using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using AtmLibrary;

namespace AtmWinForms
{
    public class AtmMainForm : Form
    {
        private enum ScreenMode
        {
            Login,
            Menu,
            Withdraw,
            Deposit,
            Transfer
        }

        private readonly Bank _bank;
        private AutomatedTellerMachine _atm;
        private ScreenMode _mode = ScreenMode.Login;
        private TextBox? _activeTextBox;

        private ComboBox _cmbAtm = null!;
        private Label _lblAtmCash = null!;
        private Label _lblScreenTitle = null!;
        private Label _lblScreenInfo = null!;
        private Label _lblField1 = null!;
        private TextBox _txtField1 = null!;
        private Label _lblField2 = null!;
        private TextBox _txtField2 = null!;
        private Button _btnActionConfirm = null!;

        private Button _btnLeftBalance = null!;
        private Button _btnLeftWithdraw = null!;
        private Button _btnLeftDeposit = null!;
        private Button _btnRightTransfer = null!;
        private Button _btnRightLogout = null!;
        private Button _btnRightQuickDemo = null!;
        private ListBox _lstLog = null!;

        public AtmMainForm()
        {
            _bank = Bank.CreateDemoBank();
            _atm = _bank.Atms[0];

            InitializeUi();
            AttachAtmEvents(_atm);
            UpdateScreen();
        }

        private void InitializeUi()
        {
            Text = $"{_bank.Name} — Банкомат";
            Size = new Size(920, 650);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(30, 41, 59);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10f);

            // Верхня панель вибору банкомату
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(15, 10, 15, 10)
            };

            var lblBank = new Label
            {
                Text = $"🏦 {_bank.Name.ToUpperInvariant()}",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                AutoSize = true,
                Location = new Point(16, 14)
            };

            _cmbAtm = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(215, 13),
                Width = 340,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White
            };
            foreach (var atm in _bank.Atms)
                _cmbAtm.Items.Add(atm);
            _cmbAtm.SelectedIndex = 0;
            _cmbAtm.SelectedIndexChanged += OnAtmChanged;

            _lblAtmCash = new Label
            {
                AutoSize = true,
                Location = new Point(575, 16),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(74, 222, 128)
            };

            topPanel.Controls.AddRange(new Control[] { lblBank, _cmbAtm, _lblAtmCash });
            Controls.Add(topPanel);

            // Ліві кнопки меню банкомату
            _btnLeftBalance = CreateBezelButton("◄ Перегляд балансу", new Point(16, 85), (s, e) =>
            {
                _atm.CheckBalance();
                UpdateScreen();
            });
            _btnLeftWithdraw = CreateBezelButton("◄ Зняття коштів", new Point(16, 145), (s, e) =>
            {
                _mode = ScreenMode.Withdraw;
                UpdateScreen();
            });
            _btnLeftDeposit = CreateBezelButton("◄ Зарахування", new Point(16, 205), (s, e) =>
            {
                _mode = ScreenMode.Deposit;
                UpdateScreen();
            });

            // Праві кнопки меню банкомату
            _btnRightTransfer = CreateBezelButton("Переказ на картку ►", new Point(515, 85), (s, e) =>
            {
                _mode = ScreenMode.Transfer;
                UpdateScreen();
            });
            _btnRightLogout = CreateBezelButton("Забрати картку ►", new Point(515, 145), (s, e) =>
            {
                _atm.Logout();
                _mode = ScreenMode.Login;
                AddLog("Картку вилучено користувачем.");
                UpdateScreen();
            });
            _btnRightQuickDemo = CreateBezelButton("Демо-картка ►", new Point(515, 205), (s, e) =>
            {
                if (_mode == ScreenMode.Login)
                {
                    _txtField1.Text = "4149-1111-2222-3333";
                    _txtField2.Text = "1234";
                    _txtField2.Focus();
                }
                else if (_mode == ScreenMode.Transfer)
                {
                    _txtField1.Text = "4149-4444-5555-6666";
                    _txtField2.Text = "500";
                    _txtField2.Focus();
                }
            });

            Controls.AddRange(new Control[]
            {
                _btnLeftBalance, _btnLeftWithdraw, _btnLeftDeposit,
                _btnRightTransfer, _btnRightLogout, _btnRightQuickDemo
            });

            // Центральний екран банкомату
            var screenPanel = new Panel
            {
                Location = new Point(185, 75),
                Size = new Size(320, 275),
                BackColor = Color.FromArgb(12, 25, 44),
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblScreenTitle = new Label
            {
                Location = new Point(12, 10),
                Size = new Size(294, 28),
                Font = new Font("Consolas", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _lblScreenInfo = new Label
            {
                Location = new Point(12, 42),
                Size = new Size(294, 72),
                Font = new Font("Consolas", 9.5f),
                ForeColor = Color.FromArgb(203, 213, 225)
            };

            _lblField1 = new Label
            {
                Location = new Point(14, 120),
                Size = new Size(290, 20),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            _txtField1 = new TextBox
            {
                Location = new Point(14, 142),
                Size = new Size(290, 26),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 11f)
            };
            _txtField1.Enter += (s, e) => _activeTextBox = _txtField1;

            _lblField2 = new Label
            {
                Location = new Point(14, 174),
                Size = new Size(290, 20),
                ForeColor = Color.FromArgb(148, 163, 184)
            };
            _txtField2 = new TextBox
            {
                Location = new Point(14, 196),
                Size = new Size(290, 26),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 11f)
            };
            _txtField2.Enter += (s, e) => _activeTextBox = _txtField2;

            _btnActionConfirm = new Button
            {
                Location = new Point(14, 232),
                Size = new Size(290, 32),
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Text = "Підтвердити"
            };
            _btnActionConfirm.FlatAppearance.BorderSize = 0;
            _btnActionConfirm.Click += OnConfirmAction;

            screenPanel.Controls.AddRange(new Control[]
            {
                _lblScreenTitle, _lblScreenInfo,
                _lblField1, _txtField1,
                _lblField2, _txtField2,
                _btnActionConfirm
            });
            Controls.Add(screenPanel);

            // Цифрова клавіатура банкомату
            var keypadPanel = new GroupBox
            {
                Text = "Клавіатура банкомату",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(185, 362),
                Size = new Size(320, 225)
            };

            string[] keys = { "1", "2", "3", "C", "4", "5", "6", "←", "7", "8", "9", "-", "0", "00", ".", "OK" };
            for (int i = 0; i < keys.Length; i++)
            {
                int row = i / 4;
                int col = i % 4;
                string keyText = keys[i];

                var btn = new Button
                {
                    Text = keyText,
                    Location = new Point(16 + col * 73, 26 + row * 47),
                    Size = new Size(65, 40),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = keyText switch
                    {
                        "OK" => Color.FromArgb(22, 163, 74),
                        "C" => Color.FromArgb(220, 38, 38),
                        "←" => Color.FromArgb(217, 119, 6),
                        _ => Color.FromArgb(51, 65, 85)
                    }
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += (s, e) => HandleKeypadClick(keyText);
                keypadPanel.Controls.Add(btn);
            }
            Controls.Add(keypadPanel);

            // Панель чека / журналу операцій справа
            var logGroup = new GroupBox
            {
                Text = "Журнал операцій / Чек",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(682, 75),
                Size = new Size(212, 512)
            };

            _lstLog = new ListBox
            {
                Location = new Point(8, 22),
                Size = new Size(196, 480),
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(226, 232, 240),
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 8.5f),
                HorizontalScrollbar = true
            };

            logGroup.Controls.Add(_lstLog);
            Controls.Add(logGroup);

            // Інформація про тестові картки зліва внизу
            var hintBox = new GroupBox
            {
                Text = "Тестові картки",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(16, 362),
                Size = new Size(160, 225)
            };
            var lblHint = new Label
            {
                Location = new Point(8, 24),
                Size = new Size(144, 192),
                Font = new Font("Consolas", 8f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Text = "Картка 1:\n4149-1111-2222-3333\nPIN: 1234\n\nКартка 2:\n4149-4444-5555-6666\nPIN: 4321\n\nКартка 3:\n4149-7777-8888-9999\nPIN: 0000"
            };
            hintBox.Controls.Add(lblHint);
            Controls.Add(hintBox);

            _activeTextBox = _txtField1;
        }

        private Button CreateBezelButton(string text, Point location, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(160, 44),
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            btn.Click += onClick;
            return btn;
        }

        private void AttachAtmEvents(AutomatedTellerMachine atm)
        {
            atm.AuthenticationCompleted += OnAtmEvent;
            atm.BalanceChecked += OnAtmEvent;
            atm.CashWithdrawn += OnAtmEvent;
            atm.CashDeposited += OnAtmEvent;
            atm.FundsTransferred += OnAtmEvent;
        }

        private void DetachAtmEvents(AutomatedTellerMachine atm)
        {
            atm.AuthenticationCompleted -= OnAtmEvent;
            atm.BalanceChecked -= OnAtmEvent;
            atm.CashWithdrawn -= OnAtmEvent;
            atm.CashDeposited -= OnAtmEvent;
            atm.FundsTransferred -= OnAtmEvent;
        }

        private void OnAtmChanged(object? sender, EventArgs e)
        {
            if (_cmbAtm.SelectedItem is not AutomatedTellerMachine newAtm || ReferenceEquals(newAtm, _atm))
                return;

            _atm.Logout();
            DetachAtmEvents(_atm);
            _atm = newAtm;
            AttachAtmEvents(_atm);
            _mode = ScreenMode.Login;
            AddLog($"Обрано банкомат {_atm.Id}.");
            UpdateScreen();
        }

        // Власний обробник подій банкомату для WinForms із викликом MessageBox.Show
        private void OnAtmEvent(object sender, AtmEventArgs e)
        {
            AddLog($"[{e.Timestamp:HH:mm:ss}] {e.Message}");
            MessageBox.Show(
                e.Message,
                e.IsSuccess ? "Повідомлення банкомату" : "Помилка операції",
                MessageBoxButtons.OK,
                e.IsSuccess ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void HandleKeypadClick(string key)
        {
            if (key == "OK")
            {
                OnConfirmAction(this, EventArgs.Empty);
                return;
            }

            if (_activeTextBox == null || !_activeTextBox.Visible)
                return;

            if (key == "C")
            {
                _activeTextBox.Clear();
            }
            else if (key == "←")
            {
                if (_activeTextBox.Text.Length > 0)
                    _activeTextBox.Text = _activeTextBox.Text[..^1];
            }
            else
            {
                _activeTextBox.Text += key;
            }
            _activeTextBox.SelectionStart = _activeTextBox.Text.Length;
        }

        private void OnConfirmAction(object? sender, EventArgs e)
        {
            switch (_mode)
            {
                case ScreenMode.Login:
                    if (_atm.Authenticate(_txtField1.Text.Trim(), _txtField2.Text.Trim()))
                    {
                        _mode = ScreenMode.Menu;
                    }
                    UpdateScreen();
                    break;

                case ScreenMode.Withdraw:
                    if (TryParseAmount(_txtField1.Text, out decimal withdrawSum))
                    {
                        if (_atm.Withdraw(withdrawSum))
                            _mode = ScreenMode.Menu;
                        UpdateScreen();
                    }
                    break;

                case ScreenMode.Deposit:
                    if (TryParseAmount(_txtField1.Text, out decimal depositSum))
                    {
                        if (_atm.Deposit(depositSum))
                            _mode = ScreenMode.Menu;
                        UpdateScreen();
                    }
                    break;

                case ScreenMode.Transfer:
                    if (TryParseAmount(_txtField2.Text, out decimal transferSum))
                    {
                        if (_atm.Transfer(_txtField1.Text.Trim(), transferSum))
                            _mode = ScreenMode.Menu;
                        UpdateScreen();
                    }
                    break;

                case ScreenMode.Menu:
                    _atm.CheckBalance();
                    UpdateScreen();
                    break;
            }
        }

        private bool TryParseAmount(string text, out decimal amount)
        {
            if (decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                return true;

            MessageBox.Show("Введіть коректну числову суму.", "Помилка вводу", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void UpdateScreen()
        {
            _lblAtmCash.Text = $"Готівка в {_atm.Id}: {_atm.CashAvailable:N2} грн";
            bool auth = _atm.IsAuthenticated;

            _btnLeftBalance.Enabled = auth;
            _btnLeftWithdraw.Enabled = auth;
            _btnLeftDeposit.Enabled = auth;
            _btnRightTransfer.Enabled = auth;
            _btnRightLogout.Enabled = auth;

            _txtField1.UseSystemPasswordChar = false;
            _txtField2.UseSystemPasswordChar = false;
            _txtField1.Clear();
            _txtField2.Clear();

            switch (_mode)
            {
                case ScreenMode.Login:
                    _lblScreenTitle.Text = "ВХІД У БАНКОМАТ";
                    _lblScreenInfo.Text = "Вставте картку (введіть номер)\nта введіть ваш PIN-код.\nНатисніть 'Демо-картка' для автозаповнення.";
                    _lblField1.Text = "Номер картки:";
                    _lblField2.Text = "PIN-код:";
                    _txtField2.UseSystemPasswordChar = true;
                    SetInputVisibility(true, true, "Увійти");
                    _activeTextBox = _txtField1;
                    break;

                case ScreenMode.Menu:
                    var acc = _atm.CurrentAccount!;
                    _lblScreenTitle.Text = "ГОЛОВНЕ МЕНЮ";
                    _lblScreenInfo.Text = $"Клієнт: {acc.OwnerFullName}\nКартка: {acc.GetFormattedCardNumber()}\nБаланс: {acc.Balance:N2} грн\nОберіть операцію на бічних кнопках.";
                    SetInputVisibility(false, false, "Оновити баланс");
                    break;

                case ScreenMode.Withdraw:
                    _lblScreenTitle.Text = "ЗНЯТТЯ ГОТІВКИ";
                    _lblScreenInfo.Text = $"Ваш баланс: {_atm.CurrentAccount!.Balance:N2} грн\nДоступно в банкоматі: {_atm.CashAvailable:N2} грн";
                    _lblField1.Text = "Сума зняття (грн):";
                    SetInputVisibility(true, false, "Зняти кошти");
                    _activeTextBox = _txtField1;
                    break;

                case ScreenMode.Deposit:
                    _lblScreenTitle.Text = "ЗАРАХУВАННЯ КОШТІВ";
                    _lblScreenInfo.Text = $"Поточний баланс: {_atm.CurrentAccount!.Balance:N2} грн\nВнесіть готівку у приймач.";
                    _lblField1.Text = "Сума зарахування (грн):";
                    SetInputVisibility(true, false, "Зарахувати");
                    _activeTextBox = _txtField1;
                    break;

                case ScreenMode.Transfer:
                    _lblScreenTitle.Text = "ПЕРЕКАЗ НА КАРТКУ";
                    _lblScreenInfo.Text = $"Ваш баланс: {_atm.CurrentAccount!.Balance:N2} грн\nВведіть картку отримувача та суму.";
                    _lblField1.Text = "Номер картки отримувача:";
                    _lblField2.Text = "Сума переказу (грн):";
                    SetInputVisibility(true, true, "Виконати переказ");
                    _activeTextBox = _txtField1;
                    break;
            }
        }

        private void SetInputVisibility(bool showField1, bool showField2, string confirmText)
        {
            _lblField1.Visible = showField1;
            _txtField1.Visible = showField1;
            _lblField2.Visible = showField2;
            _txtField2.Visible = showField2;
            _btnActionConfirm.Text = confirmText;
        }

        private void AddLog(string message)
        {
            _lstLog.Items.Insert(0, message);
        }
    }
}
