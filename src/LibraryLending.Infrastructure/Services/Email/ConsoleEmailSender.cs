using LibraryLending.Application.Services;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services.Email;

public class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;

    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        // Simulate email sending by logging. In real-world use SMTP or an external provider.
        _logger.LogInformation("Sending email to {To}: {Subject}\n{Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
