using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;

public class ProcessOverdueNotificationsHandler : IRequestHandler<ProcessOverdueNotificationsCommand, ProcessOverdueNotificationsResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly INotificationService _notificationService;
    private readonly ILogger<ProcessOverdueNotificationsHandler> _logger;

    public ProcessOverdueNotificationsHandler(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        INotificationService notificationService,
        ILogger<ProcessOverdueNotificationsHandler> logger)
    {
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<ProcessOverdueNotificationsResult> Handle(ProcessOverdueNotificationsCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting overdue notifications processing");

        // Get all overdue loans
        var overdueLoans = await _loanRepository.GetOverdueLoansAsync(cancellationToken);
        
        // Get pending notifications (including retries)
        var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
        var failedNotificationsForRetry = await _notificationRepository.GetFailedNotificationsForRetryAsync(cancellationToken);

        var processedCount = 0;
        var successfulCount = 0;
        var failedCount = 0;

        // Process new overdue loans
        foreach (var loan in overdueLoans)
        {
            // Check if notification already exists for this loan
            var existingNotification = await _notificationRepository.GetByLoanIdAsync(loan.Id, cancellationToken);
            if (existingNotification != null && existingNotification.IsSent)
            {
                continue; // Skip if already sent
            }

            if (existingNotification == null)
            {
                // Create new notification
                var notification = new OverdueNotification(loan.Id, loan.PatronId);
                await _notificationRepository.AddAsync(notification, cancellationToken);
                existingNotification = notification;
            }

            // Try to send notification
            var success = await TrySendNotificationAsync(existingNotification, loan, cancellationToken);
            processedCount++;
            
            if (success)
                successfulCount++;
            else
                failedCount++;
        }

        // Process failed notifications for retry
        foreach (var notification in failedNotificationsForRetry)
        {
            notification.MarkAsRetrying();
            var success = await TrySendNotificationAsync(notification, notification.Loan, cancellationToken);
            processedCount++;
            
            if (success)
                successfulCount++;
            else
                failedCount++;
        }

        _logger.LogInformation("Completed overdue notifications processing. Processed: {ProcessedCount}, Successful: {SuccessfulCount}, Failed: {FailedCount}",
            processedCount, successfulCount, failedCount);

        return new ProcessOverdueNotificationsResult(processedCount, successfulCount, failedCount);
    }

    private async Task<bool> TrySendNotificationAsync(OverdueNotification notification, Loan loan, CancellationToken cancellationToken)
    {
        try
        {
            var success = await _notificationService.SendOverdueNotificationAsync(loan, loan.Patron, cancellationToken);
            
            if (success)
            {
                notification.MarkAsSent();
                _logger.LogInformation("Successfully sent overdue notification for loan {LoanId} to patron {PatronId}", 
                    loan.Id, loan.PatronId);
            }
            else
            {
                notification.MarkAsFailed("Notification service returned false");
                _logger.LogWarning("Failed to send overdue notification for loan {LoanId} to patron {PatronId}", 
                    loan.Id, loan.PatronId);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
            return success;
        }
        catch (Exception ex)
        {
            notification.MarkAsFailed(ex.Message);
            await _notificationRepository.UpdateAsync(notification, cancellationToken);
            
            _logger.LogError(ex, "Error sending overdue notification for loan {LoanId} to patron {PatronId}", 
                loan.Id, loan.PatronId);
            
            return false;
        }
    }
}