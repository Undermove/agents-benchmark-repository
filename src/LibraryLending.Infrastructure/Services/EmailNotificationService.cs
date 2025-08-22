using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services;

public class EmailNotificationService : INotificationService
{
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(ILogger<EmailNotificationService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SendOverdueNotificationAsync(Loan loan, Patron patron, CancellationToken cancellationToken = default)
    {
        try
        {
            // Simulate email sending
            _logger.LogInformation("Sending overdue notification email to {Email} for book '{BookTitle}' (Due: {DueDate})",
                patron.Email.Value, loan.Book.Title, loan.DueAt);

            // Simulate some processing time
            await Task.Delay(100, cancellationToken);

            // For demo purposes, simulate occasional failures (10% failure rate)
            var random = new Random();
            if (random.Next(1, 11) == 1)
            {
                _logger.LogWarning("Simulated email service failure for {Email}", patron.Email.Value);
                return false;
            }

            _logger.LogInformation("Successfully sent overdue notification email to {Email}", patron.Email.Value);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send overdue notification email to {Email}", patron.Email.Value);
            return false;
        }
    }
}