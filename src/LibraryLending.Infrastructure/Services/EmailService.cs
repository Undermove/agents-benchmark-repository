using LibraryLending.Domain.Services;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        try
        {
            // Simulate email sending delay
            await Task.Delay(100, cancellationToken);

            // For v1, this is a stub that logs the email instead of actually sending it
            _logger.LogInformation("EMAIL SENT - To: {ToEmail}, Subject: {Subject}, Body: {Body}", 
                toEmail, subject, body);

            // Simulate occasional failures for testing retry logic
            var random = new Random();
            if (random.NextDouble() < 0.1) // 10% failure rate
            {
                _logger.LogWarning("Simulated email service failure for {ToEmail}", toEmail);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {ToEmail}", toEmail);
            return false;
        }
    }
}