using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Lab4Core;

namespace FileEncryptorApp
{
    public class EncryptorForm : Form
    {
        private record WorkerArguments(string InputPath, string OutputPath, string Key, bool IsEncryption);

        private readonly FileEncryptor _encryptor = new();
        private readonly BackgroundWorker _worker = new();
        private readonly System.Windows.Forms.Timer _elapsedTimer = new();
        private DateTime _startTime;

        private TextBox _txtInputFile = null!;
        private TextBox _txtOutputFile = null!;
        private TextBox _txtKey = null!;
        private CheckBox _chkShowKey = null!;
        private RadioButton _rbEncrypt = null!;
        private RadioButton _rbDecrypt = null!;
        private Button _btnBrowseInput = null!;
        private Button _btnBrowseOutput = null!;
        private Button _btnStart = null!;
        private Button _btnCancel = null!;
        private ProgressBar _progressBar = null!;
        private Label _lblProgress = null!;
        private Label _lblElapsed = null!;
        private Label _lblStatus = null!;

        public EncryptorForm()
        {
            InitializeUi();
            ConfigureWorkerAndTimer();
        }

        private void InitializeUi()
        {
            Text = "Шифрування та розшифрування файлів (AES-256 / BackgroundWorker)";
            Size = new Size(680, 415);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(248, 250, 252);

            var lblHeader = new Label
            {
                Text = "Асинхронне шифрування файлів (AES-256)",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(20, 14),
                AutoSize = true
            };
            Controls.Add(lblHeader);

            // Режим роботи
            var grpMode = new GroupBox
            {
                Text = "Режим операції",
                Location = new Point(20, 48),
                Size = new Size(624, 52)
            };
            _rbEncrypt = new RadioButton
            {
                Text = "Зашифрувати файл",
                Location = new Point(18, 20),
                AutoSize = true,
                Checked = true
            };
            _rbDecrypt = new RadioButton
            {
                Text = "Розшифрувати файл",
                Location = new Point(220, 20),
                AutoSize = true
            };
            _rbEncrypt.CheckedChanged += (s, e) => SuggestOutputFileName();
            _rbDecrypt.CheckedChanged += (s, e) => SuggestOutputFileName();
            grpMode.Controls.AddRange(new Control[] { _rbEncrypt, _rbDecrypt });
            Controls.Add(grpMode);

            // Вхідний файл
            Controls.Add(new Label { Text = "Вхідний файл:", Location = new Point(20, 112), AutoSize = true });
            _txtInputFile = new TextBox { Location = new Point(20, 134), Size = new Size(512, 26), ReadOnly = true };
            _btnBrowseInput = new Button { Text = "Обрати...", Location = new Point(540, 133), Size = new Size(104, 28) };
            _btnBrowseInput.Click += OnBrowseInput;
            Controls.AddRange(new Control[] { _txtInputFile, _btnBrowseInput });

            // Вихідний файл
            Controls.Add(new Label { Text = "Вихідний файл:", Location = new Point(20, 168), AutoSize = true });
            _txtOutputFile = new TextBox { Location = new Point(20, 190), Size = new Size(512, 26) };
            _btnBrowseOutput = new Button { Text = "Зберегти як...", Location = new Point(540, 189), Size = new Size(104, 28) };
            _btnBrowseOutput.Click += OnBrowseOutput;
            Controls.AddRange(new Control[] { _txtOutputFile, _btnBrowseOutput });

            // Ключ шифрування
            Controls.Add(new Label { Text = "Ключ шифрування (пароль):", Location = new Point(20, 224), AutoSize = true });
            _txtKey = new TextBox { Location = new Point(20, 246), Size = new Size(465, 26), UseSystemPasswordChar = true };
            _chkShowKey = new CheckBox { Text = "Показати ключ", Location = new Point(496, 248), AutoSize = true };
            _chkShowKey.CheckedChanged += (s, e) => _txtKey.UseSystemPasswordChar = !_chkShowKey.Checked;
            Controls.AddRange(new Control[] { _txtKey, _chkShowKey });

            // Прогрес і таймер
            _progressBar = new ProgressBar { Location = new Point(20, 288), Size = new Size(624, 24), Minimum = 0, Maximum = 100 };
            _lblProgress = new Label { Text = "Прогрес: 0%", Location = new Point(20, 316), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            _lblElapsed = new Label { Text = "Час виконання: 00:00.0", Location = new Point(210, 316), AutoSize = true };
            _lblStatus = new Label { Text = "Готово до роботи", Location = new Point(420, 316), AutoSize = true, ForeColor = Color.FromArgb(37, 99, 235) };
            Controls.AddRange(new Control[] { _progressBar, _lblProgress, _lblElapsed, _lblStatus });

            // Керування запуском
            _btnStart = new Button
            {
                Text = "Виконати",
                Location = new Point(384, 344),
                Size = new Size(130, 32),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _btnStart.FlatAppearance.BorderSize = 0;
            _btnStart.Click += OnStartClick;

            _btnCancel = new Button
            {
                Text = "Скасувати",
                Location = new Point(524, 344),
                Size = new Size(120, 32),
                Enabled = false
            };
            _btnCancel.Click += (s, e) =>
            {
                if (_worker.IsBusy)
                {
                    _worker.CancelAsync();
                    _lblStatus.Text = "Скасування...";
                }
            };

            Controls.AddRange(new Control[] { _btnStart, _btnCancel });
        }

        private void ConfigureWorkerAndTimer()
        {
            _worker.WorkerReportsProgress = true;
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += Worker_DoWork;
            _worker.ProgressChanged += Worker_ProgressChanged;
            _worker.RunWorkerCompleted += Worker_RunWorkerCompleted;

            _elapsedTimer.Interval = 100;
            _elapsedTimer.Tick += (s, e) =>
            {
                TimeSpan elapsed = DateTime.Now - _startTime;
                _lblElapsed.Text = $"Час виконання: {elapsed:mm\\:ss\\.f}";
            };
        }

        private void OnBrowseInput(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Оберіть файл для обробки",
                Filter = _rbDecrypt.Checked
                    ? "Зашифровані файли (*.enc)|*.enc|Усі файли (*.*)|*.*"
                    : "Усі файли (*.*)|*.*"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _txtInputFile.Text = dialog.FileName;
                SuggestOutputFileName();
            }
        }

        private void OnBrowseOutput(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Оберіть файл для збереження результату",
                FileName = Path.GetFileName(_txtOutputFile.Text),
                Filter = "Усі файли (*.*)|*.*"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _txtOutputFile.Text = dialog.FileName;
            }
        }

        private void SuggestOutputFileName()
        {
            if (string.IsNullOrWhiteSpace(_txtInputFile.Text))
                return;

            string input = _txtInputFile.Text;
            if (_rbEncrypt.Checked)
            {
                _txtOutputFile.Text = input + ".enc";
            }
            else
            {
                if (input.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
                {
                    string withoutEnc = input[..^4];
                    string dir = Path.GetDirectoryName(withoutEnc) ?? "";
                    string name = Path.GetFileNameWithoutExtension(withoutEnc);
                    string ext = Path.GetExtension(withoutEnc);
                    _txtOutputFile.Text = Path.Combine(dir, $"{name}_decrypted{ext}");
                }
                else
                {
                    _txtOutputFile.Text = input + ".dec";
                }
            }
        }

        private void OnStartClick(object? sender, EventArgs e)
        {
            if (_worker.IsBusy)
                return;

            if (string.IsNullOrWhiteSpace(_txtInputFile.Text) || !File.Exists(_txtInputFile.Text))
            {
                MessageBox.Show("Оберіть існуючий вхідний файл.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(_txtOutputFile.Text))
            {
                MessageBox.Show("Вкажіть шлях вихідного файлу.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(_txtKey.Text))
            {
                MessageBox.Show("Введіть ключ шифрування.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetControlsBusy(true);
            _progressBar.Value = 0;
            _lblProgress.Text = "Прогрес: 0%";
            _lblElapsed.Text = "Час виконання: 00:00.0";
            _lblStatus.Text = _rbEncrypt.Checked ? "Виконується шифрування..." : "Виконується розшифрування...";

            _startTime = DateTime.Now;
            _elapsedTimer.Start();

            var args = new WorkerArguments(
                _txtInputFile.Text,
                _txtOutputFile.Text,
                _txtKey.Text,
                _rbEncrypt.Checked);

            _worker.RunWorkerAsync(args);
        }

        private void Worker_DoWork(object? sender, DoWorkEventArgs e)
        {
            var args = (WorkerArguments)e.Argument!;

            EncryptionResult result = args.IsEncryption
                ? _encryptor.EncryptFile(
                    args.InputPath,
                    args.OutputPath,
                    args.Key,
                    percent => _worker.ReportProgress(percent),
                    () => _worker.CancellationPending)
                : _encryptor.DecryptFile(
                    args.InputPath,
                    args.OutputPath,
                    args.Key,
                    percent => _worker.ReportProgress(percent),
                    () => _worker.CancellationPending);

            if (result.WasCancelled)
            {
                e.Cancel = true;
                return;
            }

            e.Result = result;
        }

        private void Worker_ProgressChanged(object? sender, ProgressChangedEventArgs e)
        {
            int value = Math.Clamp(e.ProgressPercentage, 0, 100);
            _progressBar.Value = value;
            _lblProgress.Text = $"Прогрес: {value}%";
        }

        private void Worker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
        {
            _elapsedTimer.Stop();
            SetControlsBusy(false);

            if (e.Cancelled)
            {
                _lblStatus.Text = "Операцію скасовано";
                MessageBox.Show("Операцію було скасовано користувачем.", "Скасовано", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (e.Error != null)
            {
                _lblStatus.Text = "Помилка виконання";
                MessageBox.Show($"Помилка під час обробки файлу:\n{e.Error.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (e.Result is EncryptionResult result)
            {
                _progressBar.Value = 100;
                _lblProgress.Text = "Прогрес: 100%";
                _lblElapsed.Text = $"Час виконання: {result.Elapsed:mm\\:ss\\.fff}";
                _lblStatus.Text = "Успішно завершено";

                string actionTitle = result.IsEncryption ? "Шифрування завершено" : "Розшифрування завершено";
                string info =
                    $"Операція: {(result.IsEncryption ? "Шифрування (AES-256)" : "Розшифрування (AES-256)")}\n" +
                    $"Назва файлу: {result.OutputFileName}\n" +
                    $"Шлях: {result.OutputFilePath}\n" +
                    $"Розмір файлу: {result.GetFormattedSize()}\n" +
                    $"Затрачений час: {result.Elapsed.TotalSeconds:F3} сек";

                MessageBox.Show(info, actionTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void SetControlsBusy(bool busy)
        {
            _btnStart.Enabled = !busy;
            _btnCancel.Enabled = busy;
            _btnBrowseInput.Enabled = !busy;
            _btnBrowseOutput.Enabled = !busy;
            _txtOutputFile.Enabled = !busy;
            _txtKey.Enabled = !busy;
            _rbEncrypt.Enabled = !busy;
            _rbDecrypt.Enabled = !busy;
        }
    }
}
