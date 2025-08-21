using LibraryLending.Application.Services;
using LibraryLending.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.ProcessPendingNotifications;

public class ProcessPendingNotificationsHandler : IRequestHandler<ProcessPendingNotificationsCommand, ProcessPendingNotificationsResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<ProcessPendingNotificationsHandler> _logger;

    public ProcessPendingNotificationsHandler(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        IEmailService emailService,
        ILogger<ProcessPendingNotificationsHandler> logger)
    {
        _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ProcessPendingNotificationsResult> Handle(ProcessPendingNotificationsCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting processing of pending notifications");

        var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
        var totalProcessed = 0;
        var successfullySent = 0;
        var failed = 0;

        foreach (var notification in pendingNotifications)
        {
            totalProcessed++;

            var loan = await _loanRepository.GetByIdAsync(notification.LoanId, cancellationToken);
            if (loan == null)
            {
                _logger.LogWarning("Loan {LoanId} not found for notification {NotificationId}, marking as failed", notification.LoanId, notification.Id);
                notification.MarkAsFailed("Associated loan not found");
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                failed++;
                continue;
            }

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
                _logger.LogInformation("Successfully processed pending notification {NotificationId} for loan {LoanId}", notification.Id, loan.Id);
            }
            else
            {
                notification.MarkAsFailed("Email service unavailable");
                failed++;
                _logger.LogWarning("Failed to process pending notification {NotificationId} for loan {LoanId}", notification.Id, loan.Id);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        _logger.LogInformation("Completed processing of pending notifications. Processed: {Total}, Sent: {Sent}, Failed: {Failed}",
            totalProcessed, successfullySent, failed);

        return new ProcessPendingNotificationsResult(totalProcessed, successfullySent, failed);
    }
}