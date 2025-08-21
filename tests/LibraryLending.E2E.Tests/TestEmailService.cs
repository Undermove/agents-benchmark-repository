using LibraryLending.Application.Services;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace LibraryLending.E2E.Tests;

public class TestEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TestEmailService> _logger;

    public TestEmailService(HttpClient httpClient, ILogger<TestEmailService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> SendOverdueNotificationAsync(string email, string patronName, string bookTitle, DateTime dueDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var emailData = new
            {
                to = email,
                subject = "Overdue Book Notification",
                body = $"Dear {patronName},\n\nYour book '{bookTitle}' was due on {dueDate:yyyy-MM-dd} and is now overdue. Please return it as soon as possible.\n\nThank you,\nLibrary Management System"
            };

            var response = await _httpClient.PostAsJsonAsync("/send-email", emailData, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully sent overdue notification to {Email} for book {BookTitle}", email, bookTitle);
                return true;
            }
            else
            {
                _logger.LogWarning("Failed to send overdue notification to {Email}. Status: {StatusCode}", email, response.StatusCode);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending overdue notification to {Email}", email);
            return false;
        }
    }
}