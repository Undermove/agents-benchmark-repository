using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.Services;

public class OverdueNotificationService : IOverdueNotificationService
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<OverdueNotificationService> _logger;

    public OverdueNotificationService(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        IEmailService emailService,
        ILogger<OverdueNotificationService> logger)
    {
        _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task CheckAndSendOverdueNotificationsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting overdue notifications check");

        try
        {
            var overdueLoans = await GetOverdueLoansAsync(cancellationToken);
            
            foreach (var loan in overdueLoans)
            {
                if (await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken))
                {
                    _logger.LogDebug("Notification already exists for loan {LoanId}", loan.Id);
                    continue;
                }

                await CreateAndSendNotificationAsync(loan, cancellationToken);
            }

            _logger.LogInformation("Completed overdue notifications check. Processed {Count} loans", overdueLoans.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during overdue notifications check");
            throw;
        }
    }

    public async Task RetryFailedNotificationsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting retry of failed notifications");

        try
        {
            var notificationsToRetry = await _notificationRepository.GetNotificationsReadyForRetryAsync(cancellationToken);
            
            foreach (var notification in notificationsToRetry)
            {
                if (!notification.CanRetry())
                {
                    _logger.LogWarning("Notification {NotificationId} exceeded maximum retry attempts", notification.Id);
                    continue;
                }

                await SendNotificationAsync(notification, cancellationToken);
            }

            _logger.LogInformation("Completed retry of failed notifications. Processed {Count} notifications", notificationsToRetry.Count());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during notification retry");
            throw;
        }
    }

    private async Task<IEnumerable<Loan>> GetOverdueLoansAsync(CancellationToken cancellationToken)
    {
        var allActiveLoans = await _loanRepository.GetAllActiveLoansAsync(cancellationToken);
        return allActiveLoans.Where(loan => loan.IsOverdue);
    }

    private async Task CreateAndSendNotificationAsync(Loan loan, CancellationToken cancellationToken)
    {
        var notification = new OverdueNotification(loan.Id, loan.Patron.Email.Value);
        await _notificationRepository.AddAsync(notification, cancellationToken);

        _logger.LogDebug("Created notification {NotificationId} for loan {LoanId}", notification.Id, loan.Id);

        await SendNotificationAsync(notification, cancellationToken);
    }

    private async Task SendNotificationAsync(OverdueNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            var loan = notification.Loan;
            var emailResult = await _emailService.SendOverdueNotificationAsync(
                notification.RecipientEmail,
                loan.Patron.FullName,
                loan.Book.Title,
                loan.DueAt,
                cancellationToken);

            if (emailResult.Success)
            {
                notification.MarkAsSent(DateTime.UtcNow);
                _logger.LogInformation("Successfully sent notification {NotificationId} for loan {LoanId}", 
                    notification.Id, loan.Id);
            }
            else
            {
                notification.MarkAsFailed(emailResult.ErrorMessage ?? "Unknown error");
                _logger.LogWarning("Failed to send notification {NotificationId} for loan {LoanId}: {Error}", 
                    notification.Id, loan.Id, emailResult.ErrorMessage);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }
        catch (Exception ex)
        {
            notification.MarkAsFailed(ex.Message);
            await _notificationRepository.UpdateAsync(notification, cancellationToken);
            
            _logger.LogError(ex, "Exception occurred while sending notification {NotificationId}", notification.Id);
        }
    }
}