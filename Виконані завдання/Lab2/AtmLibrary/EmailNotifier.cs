using System;
using System.Net;
using System.Net.Mail;

namespace AtmLibrary
{
    public class EmailNotifier
    {
        public string SenderEmail { get; set; }
        public string AppPassword { get; set; }
        public string RecipientEmail { get; set; }
        public bool IsEnabled { get; set; }

        public EmailNotifier(string senderEmail = "", string appPassword = "", string recipientEmail = "", bool isEnabled = false)
        {
            SenderEmail = senderEmail;
            AppPassword = appPassword;
            RecipientEmail = recipientEmail;
            IsEnabled = isEnabled;
        }

        public void OnAtmOperation(object sender, AtmEventArgs e)
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(SenderEmail) ||
                string.IsNullOrWhiteSpace(AppPassword) || string.IsNullOrWhiteSpace(RecipientEmail))
            {
                return;
            }

            try
            {
                using var smtpClient = new SmtpClient("smtp.gmail.com")
                {
                    Port = 587,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(SenderEmail, AppPassword),
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network
                };

                string subject = $"Банкомат: {e.OperationType} ({e.Timestamp:HH:mm:ss})";
                smtpClient.Send(SenderEmail, RecipientEmail, subject, e.Message);
            }
            catch
            {
                // Ігноруємо помилки SMTP у демонстраційному режимі, щоб не переривати роботу банкомату
            }
        }
    }
}
