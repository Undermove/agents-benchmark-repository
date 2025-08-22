using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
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

        var result = new ProcessOverdueNotificationsResult();
        var errors = new List<string>();

        try
        {
            // Get all overdue loans
            var overdueLoans = await _loanRepository.GetOverdueLoansAsync(cancellationToken);
            var loansToProcess = new List<Loan>();

            // Filter loans that don't already have notifications
            foreach (var loan in overdueLoans)
            {
                var existingNotification = await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken);
                if (!existingNotification)
                {
                    loansToProcess.Add(loan);
                }
            }

            // Process pending and retry notifications
            var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
            var retryNotifications = await _notificationRepository.GetFailedNotificationsForRetryAsync(cancellationToken);

            var allNotificationsToProcess = new List<OverdueNotification>();
            
            // Create new notifications for overdue loans
            foreach (var loan in loansToProcess)
            {
                var notification = new OverdueNotification(loan.Id, loan.PatronId);
                await _notificationRepository.AddAsync(notification, cancellationToken);
                
                // Load the notification with its related entities
                var loadedNotification = await _notificationRepository.GetByLoanIdAsync(loan.Id, cancellationToken);
                if (loadedNotification != null)
                {
                    allNotificationsToProcess.Add(loadedNotification);
                }
            }

            // Add pending and retry notifications
            allNotificationsToProcess.AddRange(pendingNotifications);
            allNotificationsToProcess.AddRange(retryNotifications);

            int successfulCount = 0;
            int failedCount = 0;

            // Process all notifications
            foreach (var notification in allNotificationsToProcess)
            {
                try
                {
                    var success = await _notificationService.SendOverdueNotificationAsync(
                        notification.Loan, 
                        notification.Patron, 
                        cancellationToken);

                    if (success)
                    {
                        notification.MarkAsSent();
                        successfulCount++;
                        _logger.LogInformation("Successfully sent notification for loan {LoanId}", notification.LoanId);
                    }
                    else
                    {
                        var errorMessage = "Failed to send notification - service returned false";
                        notification.MarkAsFailed(errorMessage);
                        failedCount++;
                        errors.Add($"Loan {notification.LoanId}: {errorMessage}");
                        _logger.LogWarning("Failed to send notification for loan {LoanId}: {Error}", notification.LoanId, errorMessage);
                    }

                    await _notificationRepository.UpdateAsync(notification, cancellationToken);
                }
                catch (Exception ex)
                {
                    var errorMessage = $"Exception occurred while sending notification: {ex.Message}";
                    notification.MarkAsFailed(errorMessage);
                    failedCount++;
                    errors.Add($"Loan {notification.LoanId}: {errorMessage}");
                    _logger.LogError(ex, "Exception occurred while sending notification for loan {LoanId}", notification.LoanId);
                    
                    await _notificationRepository.UpdateAsync(notification, cancellationToken);
                }
            }

            result = result with
            {
                ProcessedCount = allNotificationsToProcess.Count,
                SuccessfulCount = successfulCount,
                FailedCount = failedCount,
                Errors = errors
            };

            _logger.LogInformation("Completed overdue notifications processing. Processed: {ProcessedCount}, Successful: {SuccessfulCount}, Failed: {FailedCount}", 
                result.ProcessedCount, result.SuccessfulCount, result.FailedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred during overdue notifications processing");
            errors.Add($"General error: {ex.Message}");
            result = result with { Errors = errors };
        }

        return result;
    }
}