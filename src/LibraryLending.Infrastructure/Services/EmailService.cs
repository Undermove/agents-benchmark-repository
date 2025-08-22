using LibraryLending.Application.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace LibraryLending.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(HttpClient httpClient, IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<EmailResult> SendOverdueNotificationAsync(string recipientEmail, string recipientName, 
        string bookTitle, DateTime dueDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var emailData = new
            {
                to = recipientEmail,
                subject = "Library Book Overdue Notice",
                body = CreateEmailBody(recipientName, bookTitle, dueDate)
            };

            var json = JsonSerializer.Serialize(emailData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync($"{_settings.BaseUrl}/send-email", content, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully sent overdue notification to {Email}", recipientEmail);
                return EmailResult.Successful();
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Failed to send email to {Email}. Status: {StatusCode}, Response: {Response}",
                    recipientEmail, response.StatusCode, errorContent);
                return EmailResult.Failed($"HTTP {response.StatusCode}: {errorContent}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while sending email to {Email}", recipientEmail);
            return EmailResult.Failed(ex.Message);
        }
    }

    private static string CreateEmailBody(string recipientName, string bookTitle, DateTime dueDate)
    {
        var daysOverdue = (DateTime.UtcNow - dueDate).Days;
        
        return $@"
Dear {recipientName},

This is a reminder that you have an overdue book from the library:

Book: {bookTitle}
Due Date: {dueDate:yyyy-MM-dd}
Days Overdue: {daysOverdue}

Please return this book as soon as possible to avoid additional late fees.

Thank you,
Library Management System
";
    }
}

public class EmailSettings
{
    public string BaseUrl { get; set; } = string.Empty;
}