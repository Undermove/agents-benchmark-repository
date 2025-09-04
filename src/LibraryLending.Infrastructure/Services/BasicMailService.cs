using LibraryLending.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace LibraryLending.Infrastructure.Services
{
    public class BasicMailService : IMailService
    {
        private readonly ILogger<BasicMailService> _logger;

        public BasicMailService(ILogger<BasicMailService> logger)
        {
            _logger = logger;
        }

        public async Task SendEmailAsync(string recipientEmail, string subject, string body)
        {
            try
            {
                // Replace with real SMTP server configuration
                var smtpClient = new SmtpClient("smtp.example.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential("username", "password"),
                    EnableSsl = true
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress("noreply@example.com"),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = false
                };
                mailMessage.To.Add(recipientEmail);

                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation($"Email sent to {recipientEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email to {recipientEmail}: {ex.Message}");
                throw;
            }
        }
    }
}
