using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace ClinicManagementSystem.Services
{
    // Sends real emails via SMTP when EmailSettings:SmtpHost is configured.
    // Falls back to logging the email body (and never throwing) when it is not,
    // so the app keeps working in dev/demo environments without SMTP set up.
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IOptions<EmailSettings> settings, ILogger<SmtpEmailSender> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
            {
                _logger.LogWarning(
                    "EmailSettings:SmtpHost غير مُعد. لم يتم إرسال البريد فعلياً. المستلم: {To}, الموضوع: {Subject}\n{Body}",
                    toEmail, subject, htmlBody);
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(_settings.SenderEmail, _settings.SenderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
            {
                EnableSsl = _settings.UseSsl,
                Credentials = new NetworkCredential(_settings.Username, _settings.Password)
            };

            try
            {
                await client.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                // Don't let an email provider outage break the user-facing flow
                // (registration, password reset); log it so an admin can follow up.
                _logger.LogError(ex, "فشل إرسال البريد الإلكتروني إلى {To}", toEmail);
            }
        }
    }
}
