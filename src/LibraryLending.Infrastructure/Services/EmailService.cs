using LibraryLending.Domain.Services;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services;

/// <summary>
/// Email service implementation for sending notifications.
/// In this v1 implementation, it's a stub that can be configured to succeed or fail for testing.
/// In production, this would integrate with a real email provider like SendGrid, AWS SES, etc.
/// </summary>
public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly EmailServiceConfiguration _configuration;

    public EmailService(ILogger<EmailService> logger, EmailServiceConfiguration configuration)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<bool> SendEmailAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Attempting to send email to {Email} with subject '{Subject}'", to, subject);

            // In test mode, simulate email sending behavior
            if (_configuration.IsTestMode)
            {
                await SimulateEmailSendingAsync(cancellationToken);
                
                if (_configuration.ShouldFailInTestMode)
                {
                    _logger.LogWarning("Email sending failed (test mode configured to fail)");
                    return false;
                }
                
                _logger.LogInformation("Email sent successfully (test mode)");
                return true;
            }

            // Production implementation would go here
            // For now, this is a stub that always succeeds in non-test mode
            await Task.Delay(100, cancellationToken); // Simulate network call
            
            _logger.LogInformation("Email sent successfully to {Email}", to);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Email}", to);
            return false;
        }
    }

    private async Task SimulateEmailSendingAsync(CancellationToken cancellationToken)
    {
        // Simulate network delay
        await Task.Delay(_configuration.TestModeDelayMs, cancellationToken);

        // Simulate occasional failures in test mode
        if (_configuration.TestModeFailureRate > 0)
        {
            var random = new Random();
            if (random.NextDouble() < _configuration.TestModeFailureRate)
            {
                throw new InvalidOperationException("Simulated email service failure");
            }
        }
    }
}

/// <summary>
/// Configuration for the email service.
/// </summary>
public class EmailServiceConfiguration
{
    public bool IsTestMode { get; set; } = false;
    public bool ShouldFailInTestMode { get; set; } = false;
    public int TestModeDelayMs { get; set; } = 50;
    public double TestModeFailureRate { get; set; } = 0.0; // 0.0 = never fail, 1.0 = always fail
    public string? SmtpServer { get; set; }
    public int SmtpPort { get; set; } = 587;
    public string? SmtpUsername { get; set; }
    public string? SmtpPassword { get; set; }
    public string? FromAddress { get; set; }
    public string? FromName { get; set; }
}