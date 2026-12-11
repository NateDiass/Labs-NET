using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Lab4Core
{
    public class EncryptionResult
    {
        public string InputFilePath { get; init; } = "";
        public string OutputFilePath { get; init; } = "";
        public string OutputFileName => Path.GetFileName(OutputFilePath);
        public long OutputFileSizeBytes { get; init; }
        public TimeSpan Elapsed { get; init; }
        public bool IsEncryption { get; init; }
        public bool WasCancelled { get; init; }

        public string GetFormattedSize()
        {
            double size = OutputFileSizeBytes;
            string[] units = { "Б", "КБ", "МБ", "ГБ" };
            int unitIndex = 0;
            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }
            return $"{size:N2} {units[unitIndex]} ({OutputFileSizeBytes:N0} байт)";
        }
    }

    /// <summary>
    /// Універсальний клас для потокового шифрування та розшифрування файлів довільного розміру і формату (AES-256).
    /// Не залежить від графічного інтерфейсу.
    /// </summary>
    public class FileEncryptor
    {
        private const int BufferSize = 64 * 1024; // 64 КБ

        public EncryptionResult EncryptFile(
            string inputPath,
            string outputPath,
            string passwordKey,
            Action<int>? reportProgress = null,
            Func<bool>? isCancellationRequested = null)
        {
            ValidateParameters(inputPath, outputPath, passwordKey);

            var stopwatch = Stopwatch.StartNew();
            byte[] key = DeriveKey(passwordKey);

            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.GenerateIV();

            long totalBytes = new FileInfo(inputPath).Length;
            long processedBytes = 0;
            int lastPercent = -1;

            try
            {
                using (var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize))
                using (var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize))
                {
                    // Записуємо IV у початок зашифрованого файлу
                    outputStream.Write(aes.IV, 0, aes.IV.Length);

                    using var cryptoStream = new CryptoStream(outputStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
                    byte[] buffer = new byte[BufferSize];
                    int bytesRead;

                    while ((bytesRead = inputStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (isCancellationRequested?.Invoke() == true)
                        {
                            cryptoStream.Close();
                            outputStream.Close();
                            TryDeletePartialFile(outputPath);
                            stopwatch.Stop();
                            return new EncryptionResult
                            {
                                InputFilePath = inputPath,
                                OutputFilePath = outputPath,
                                Elapsed = stopwatch.Elapsed,
                                IsEncryption = true,
                                WasCancelled = true
                            };
                        }

                        cryptoStream.Write(buffer, 0, bytesRead);
                        processedBytes += bytesRead;

                        int percent = totalBytes > 0 ? (int)((processedBytes * 100L) / totalBytes) : 100;
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            reportProgress?.Invoke(Math.Clamp(percent, 0, 100));
                        }
                    }

                    cryptoStream.FlushFinalBlock();
                }

                reportProgress?.Invoke(100);
                stopwatch.Stop();

                return new EncryptionResult
                {
                    InputFilePath = inputPath,
                    OutputFilePath = outputPath,
                    OutputFileSizeBytes = new FileInfo(outputPath).Length,
                    Elapsed = stopwatch.Elapsed,
                    IsEncryption = true,
                    WasCancelled = false
                };
            }
            catch
            {
                TryDeletePartialFile(outputPath);
                throw;
            }
        }

        public EncryptionResult DecryptFile(
            string inputPath,
            string outputPath,
            string passwordKey,
            Action<int>? reportProgress = null,
            Func<bool>? isCancellationRequested = null)
        {
            ValidateParameters(inputPath, outputPath, passwordKey);

            var stopwatch = Stopwatch.StartNew();
            byte[] key = DeriveKey(passwordKey);

            long totalFileBytes = new FileInfo(inputPath).Length;
            if (totalFileBytes < 16)
                throw new InvalidDataException("Файл занадто малий або не є коректним зашифрованим файлом.");

            long payloadBytes = totalFileBytes - 16;
            long processedBytes = 0;
            int lastPercent = -1;

            try
            {
                using (var inputStream = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize))
                {
                    byte[] iv = new byte[16];
                    int ivRead = inputStream.Read(iv, 0, iv.Length);
                    if (ivRead < 16)
                        throw new InvalidDataException("Не вдалося зчитати вектор ініціалізації (IV).");

                    using var aes = Aes.Create();
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = key;
                    aes.IV = iv;

                    using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize);
                    using var cryptoStream = new CryptoStream(inputStream, aes.CreateDecryptor(), CryptoStreamMode.Read);

                    byte[] buffer = new byte[BufferSize];
                    int bytesRead;

                    while ((bytesRead = cryptoStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (isCancellationRequested?.Invoke() == true)
                        {
                            outputStream.Close();
                            TryDeletePartialFile(outputPath);
                            stopwatch.Stop();
                            return new EncryptionResult
                            {
                                InputFilePath = inputPath,
                                OutputFilePath = outputPath,
                                Elapsed = stopwatch.Elapsed,
                                IsEncryption = false,
                                WasCancelled = true
                            };
                        }

                        outputStream.Write(buffer, 0, bytesRead);
                        processedBytes += bytesRead;

                        int percent = payloadBytes > 0 ? (int)((processedBytes * 100L) / payloadBytes) : 100;
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            reportProgress?.Invoke(Math.Clamp(percent, 0, 100));
                        }
                    }
                }

                reportProgress?.Invoke(100);
                stopwatch.Stop();

                return new EncryptionResult
                {
                    InputFilePath = inputPath,
                    OutputFilePath = outputPath,
                    OutputFileSizeBytes = new FileInfo(outputPath).Length,
                    Elapsed = stopwatch.Elapsed,
                    IsEncryption = false,
                    WasCancelled = false
                };
            }
            catch (CryptographicException)
            {
                TryDeletePartialFile(outputPath);
                throw new CryptographicException("Невірний ключ розшифрування або пошкоджений файл.");
            }
            catch
            {
                TryDeletePartialFile(outputPath);
                throw;
            }
        }

        private static byte[] DeriveKey(string passwordKey)
        {
            return SHA256.HashData(Encoding.UTF8.GetBytes(passwordKey));
        }

        private static void ValidateParameters(string inputPath, string outputPath, string passwordKey)
        {
            if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
                throw new FileNotFoundException("Вхідний файл не знайдено.", inputPath);
            if (string.IsNullOrWhiteSpace(outputPath))
                throw new ArgumentException("Не вказано шлях для вихідного файлу.", nameof(outputPath));
            if (string.Equals(Path.GetFullPath(inputPath), Path.GetFullPath(outputPath), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Вхідний і вихідний файли повинні відрізнятися.");
            if (string.IsNullOrWhiteSpace(passwordKey))
                throw new ArgumentException("Ключ шифрування не може бути порожнім.", nameof(passwordKey));
        }

        private static void TryDeletePartialFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Ігноруємо помилку видалення тимчасового файлу
            }
        }
    }
}
