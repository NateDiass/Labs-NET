using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;

namespace Lab4Core
{
    /// <summary>
    /// Універсальний сервіс керування процесами операційної системи без прив'язки до інтерфейсу.
    /// </summary>
    public class ProcessManagerService
    {
        public List<ProcessInfoDto> GetRunningProcesses(string? filter = null)
        {
            var result = new List<ProcessInfoDto>();
            Process[] processes = Process.GetProcesses();

            foreach (var proc in processes)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(filter) &&
                        !proc.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                        !proc.Id.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string startTimeText = "Системний";
                    try
                    {
                        startTimeText = proc.StartTime.ToString("dd.MM.yyyy HH:mm:ss");
                    }
                    catch
                    {
                        // Для системних процесів доступ до StartTime може бути обмежений ОС
                    }

                    ProcessPriorityClass? priority = null;
                    string priorityText = "Обмежено";
                    try
                    {
                        priority = proc.PriorityClass;
                        priorityText = priority.Value.ToString();
                    }
                    catch
                    {
                        // Доступ до PriorityClass може бути обмежений для захищених процесів
                    }

                    int threads = 0;
                    try
                    {
                        threads = proc.Threads.Count;
                    }
                    catch
                    {
                        threads = 0;
                    }

                    result.Add(new ProcessInfoDto
                    {
                        Id = proc.Id,
                        Name = proc.ProcessName,
                        MemoryMb = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 2),
                        StartTimeText = startTimeText,
                        PriorityClass = priority,
                        PriorityText = priorityText,
                        ThreadCount = threads
                    });
                }
                catch
                {
                    // Процес міг завершитися під час опитування
                }
                finally
                {
                    proc.Dispose();
                }
            }

            return result
                .OrderByDescending(p => p.MemoryMb)
                .ToList();
        }

        public Process StartProgram(string fileName, string? arguments = null)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("Ім'я програми не може бути порожнім.", nameof(fileName));

            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? "",
                UseShellExecute = true
            };

            return Process.Start(startInfo)
                ?? throw new InvalidOperationException($"Не вдалося запустити програму '{fileName}'.");
        }

        public void StopProcess(int processId)
        {
            using var proc = Process.GetProcessById(processId);
            proc.Kill(entireProcessTree: true);
            proc.WaitForExit(3000);
        }

        public void ChangePriority(int processId, ProcessPriorityClass newPriority)
        {
            try
            {
                using var proc = Process.GetProcessById(processId);
                proc.PriorityClass = newPriority;
            }
            catch (Win32Exception ex)
            {
                throw new InvalidOperationException(
                    $"Недостатньо прав для зміни пріоритету процесу (PID {processId}): {ex.Message}", ex);
            }
        }
    }
}
