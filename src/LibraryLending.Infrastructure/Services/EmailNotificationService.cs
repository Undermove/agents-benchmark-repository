using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Services;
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
            _logger.LogInformation("Sending overdue notification for loan {LoanId} to patron {PatronEmail}", 
                loan.Id, patron.Email);

            // Simulate email sending
            await Task.Delay(100, cancellationToken); // Simulate network delay

            // For testing purposes, we'll simulate failures based on patron email
            if (patron.Email.Value.Contains("fail"))
            {
                _logger.LogWarning("Simulated email sending failure for {PatronEmail}", patron.Email);
                return false;
            }

            if (patron.Email.Value.Contains("exception"))
            {
                throw new InvalidOperationException("Simulated email service exception");
            }

            _logger.LogInformation("Successfully sent overdue notification for loan {LoanId} to patron {PatronEmail}", 
                loan.Id, patron.Email);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending overdue notification for loan {LoanId} to patron {PatronEmail}", 
                loan.Id, patron.Email);
            throw;
        }
    }
}