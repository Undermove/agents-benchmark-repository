using LibraryLending.Application.Services;
using LibraryLending.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;

public class RetryFailedNotificationsHandler : IRequestHandler<RetryFailedNotificationsCommand, RetryFailedNotificationsResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<RetryFailedNotificationsHandler> _logger;

    public RetryFailedNotificationsHandler(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        IEmailService emailService,
        ILogger<RetryFailedNotificationsHandler> logger)
    {
        _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RetryFailedNotificationsResult> Handle(RetryFailedNotificationsCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting retry of failed notifications");

        var failedNotifications = await _notificationRepository.GetFailedNotificationsAsync(cancellationToken);
        var totalRetried = 0;
        var successfullySent = 0;
        var stillFailed = 0;

        foreach (var notification in failedNotifications.Where(n => n.CanRetry()))
        {
            totalRetried++;

            var loan = await _loanRepository.GetByIdAsync(notification.LoanId, cancellationToken);
            if (loan == null)
            {
                _logger.LogWarning("Loan {LoanId} not found for notification {NotificationId}, skipping", notification.LoanId, notification.Id);
                continue;
            }

            notification.ResetForRetry();
            await _notificationRepository.UpdateAsync(notification, cancellationToken);

            var emailSent = await _emailService.SendOverdueNotificationAsync(
                loan.Patron.Email.Value,
                loan.Patron.FullName,
                loan.Book.Title,
                loan.DueAt,
                cancellationToken);

            if (emailSent)
            {
                notification.MarkAsSent();
                successfullySent++;
                _logger.LogInformation("Successfully retried notification {NotificationId} for loan {LoanId}", notification.Id, loan.Id);
            }
            else
            {
                notification.MarkAsFailed("Email service still unavailable");
                stillFailed++;
                _logger.LogWarning("Failed to retry notification {NotificationId} for loan {LoanId}", notification.Id, loan.Id);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        _logger.LogInformation("Completed retry of failed notifications. Retried: {Total}, Sent: {Sent}, Still Failed: {Failed}",
            totalRetried, successfullySent, stillFailed);

        return new RetryFailedNotificationsResult(totalRetried, successfullySent, stillFailed);
    }
}