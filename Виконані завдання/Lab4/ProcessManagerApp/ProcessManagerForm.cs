using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Lab4Core;

namespace ProcessManagerApp
{
    public class ProcessManagerForm : Form
    {
        private readonly ProcessManagerService _service = new();
        private DataGridView _grid = null!;
        private TextBox _txtFilter = null!;
        private ComboBox _cmbPriority = null!;
        private Label _lblStatus = null!;
        private Button _btnRefresh = null!;
        private Button _btnKill = null!;
        private Button _btnChangePriority = null!;

        public ProcessManagerForm()
        {
            InitializeUi();
            Shown += async (s, e) => await RefreshProcessesAsync();
        }

        private void InitializeUi()
        {
            Text = "Менеджер процесів (.NET)";
            Size = new Size(980, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(248, 250, 252);

            // Верхня панель швидкого запуску 5 програм (Калькулятор, Word + 3 на вибір)
            var launchGroup = new GroupBox
            {
                Text = "Швидкий запуск програм",
                Location = new Point(14, 10),
                Size = new Size(936, 62),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var programs = new (string Label, string Executable)[]
            {
                ("Калькулятор", "calc.exe"),
                ("Microsoft Word", "winword.exe"),
                ("Блокнот", "notepad.exe"),
                ("Paint", "mspaint.exe"),
                ("Командний рядок", "cmd.exe")
            };

            int x = 14;
            foreach (var (label, exe) in programs)
            {
                var btn = new Button
                {
                    Text = label,
                    Location = new Point(x, 22),
                    Size = new Size(172, 30),
                    BackColor = Color.FromArgb(30, 64, 175),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btn.FlatAppearance.BorderSize = 0;
                btn.Click += async (s, e) => await LaunchProgramAsync(label, exe);
                launchGroup.Controls.Add(btn);
                x += 182;
            }
            Controls.Add(launchGroup);

            // Панель фільтрації та керування вибраним процесом
            var controlPanel = new Panel
            {
                Location = new Point(14, 78),
                Size = new Size(936, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            var lblFilter = new Label { Text = "Пошук:", Location = new Point(0, 10), AutoSize = true };
            _txtFilter = new TextBox { Location = new Point(56, 7), Size = new Size(190, 26) };
            _txtFilter.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await RefreshProcessesAsync();
                }
            };

            _btnRefresh = new Button
            {
                Text = "Оновити список",
                Location = new Point(256, 6),
                Size = new Size(135, 28)
            };
            _btnRefresh.Click += async (s, e) => await RefreshProcessesAsync();

            _btnKill = new Button
            {
                Text = "Зупинити процес",
                Location = new Point(405, 6),
                Size = new Size(145, 28),
                BackColor = Color.FromArgb(220, 38, 38),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnKill.FlatAppearance.BorderSize = 0;
            _btnKill.Click += OnKillSelectedProcess;

            var lblPrio = new Label { Text = "Пріоритет:", Location = new Point(568, 10), AutoSize = true };
            _cmbPriority = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(645, 7),
                Size = new Size(130, 26)
            };
            _cmbPriority.Items.AddRange(new object[]
            {
                ProcessPriorityClass.Idle,
                ProcessPriorityClass.BelowNormal,
                ProcessPriorityClass.Normal,
                ProcessPriorityClass.AboveNormal,
                ProcessPriorityClass.High,
                ProcessPriorityClass.RealTime
            });
            _cmbPriority.SelectedItem = ProcessPriorityClass.Normal;

            _btnChangePriority = new Button
            {
                Text = "Змінити пріоритет",
                Location = new Point(783, 6),
                Size = new Size(150, 28),
                BackColor = Color.FromArgb(15, 118, 110),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnChangePriority.FlatAppearance.BorderSize = 0;
            _btnChangePriority.Click += OnChangePriority;

            controlPanel.Controls.AddRange(new Control[]
            {
                lblFilter, _txtFilter, _btnRefresh, _btnKill,
                lblPrio, _cmbPriority, _btnChangePriority
            });
            Controls.Add(controlPanel);

            // Таблиця процесів
            _grid = new DataGridView
            {
                Location = new Point(14, 124),
                Size = new Size(936, 444),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoGenerateColumns = false,
                BackgroundColor = Color.White,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "PID", FillWeight = 12 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name", HeaderText = "Назва процесу", FillWeight = 28 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "MemoryMb",
                HeaderText = "Пам'ять (МБ)",
                FillWeight = 15,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StartTimeText", HeaderText = "Час запуску", FillWeight = 22 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PriorityText", HeaderText = "Пріоритет", FillWeight = 13 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = "ThreadCount",
                HeaderText = "Потоки",
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
            });

            Controls.Add(_grid);

            _lblStatus = new Label
            {
                Text = "Завантаження списку процесів...",
                Location = new Point(14, 574),
                Size = new Size(936, 22),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            Controls.Add(_lblStatus);
        }

        private async Task RefreshProcessesAsync()
        {
            _btnRefresh.Enabled = false;
            _lblStatus.Text = "Оновлення списку процесів...";

            try
            {
                string filter = _txtFilter.Text.Trim();
                List<ProcessInfoDto> list = await Task.Run(() => _service.GetRunningProcesses(filter));
                _grid.DataSource = list;
                _lblStatus.Text = $"Знайдено процесів: {list.Count} (оновлено о {DateTime.Now:HH:mm:ss})";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка отримання процесів: {ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnRefresh.Enabled = true;
            }
        }

        private async Task LaunchProgramAsync(string displayName, string executable)
        {
            try
            {
                _service.StartProgram(executable);
                _lblStatus.Text = $"Запущено програму: {displayName} ({executable})";
                await Task.Delay(500);
                await RefreshProcessesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не вдалося запустити '{displayName}' ({executable}):\n{ex.Message}",
                    "Помилка запуску",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private ProcessInfoDto? GetSelectedProcess()
        {
            if (_grid.SelectedRows.Count == 0)
                return null;
            return _grid.SelectedRows[0].DataBoundItem as ProcessInfoDto;
        }

        private async void OnKillSelectedProcess(object? sender, EventArgs e)
        {
            var selected = GetSelectedProcess();
            if (selected == null)
            {
                MessageBox.Show("Оберіть процес у таблиці.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Ви справді бажаєте зупинити процес '{selected.Name}' (PID: {selected.Id})?",
                "Підтвердження зупинки",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
                return;

            try
            {
                _service.StopProcess(selected.Id);
                _lblStatus.Text = $"Процес {selected.Name} (PID {selected.Id}) успішно зупинено.";
                await RefreshProcessesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося зупинити процес:\n{ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void OnChangePriority(object? sender, EventArgs e)
        {
            var selected = GetSelectedProcess();
            if (selected == null)
            {
                MessageBox.Show("Оберіть процес у таблиці.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_cmbPriority.SelectedItem is not ProcessPriorityClass targetPriority)
                return;

            try
            {
                _service.ChangePriority(selected.Id, targetPriority);
                _lblStatus.Text = $"Пріоритет процесу {selected.Name} (PID {selected.Id}) змінено на {targetPriority}.";
                await RefreshProcessesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка зміни пріоритету", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
