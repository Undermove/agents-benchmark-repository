using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.SendOverdueNotifications;

public class SendOverdueNotificationsHandler : IRequestHandler<SendOverdueNotificationsCommand, SendOverdueNotificationsResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<SendOverdueNotificationsHandler> _logger;

    public SendOverdueNotificationsHandler(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        IEmailService emailService,
        ILogger<SendOverdueNotificationsHandler> logger)
    {
        _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<SendOverdueNotificationsResult> Handle(SendOverdueNotificationsCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting overdue notifications check");

        var overdueLoans = await _loanRepository.GetOverdueLoansAsync(cancellationToken);
        var totalProcessed = 0;
        var successfullySent = 0;
        var failed = 0;

        foreach (var loan in overdueLoans)
        {
            totalProcessed++;

            var hasExistingNotification = await _notificationRepository.HasSentNotificationForLoanAsync(loan.Id, cancellationToken);
            if (hasExistingNotification)
            {
                _logger.LogDebug("Notification already sent for loan {LoanId}, skipping", loan.Id);
                continue;
            }

            var notification = new OverdueNotification(loan.Id, loan.Patron.Email.Value);
            await _notificationRepository.AddAsync(notification, cancellationToken);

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
                _logger.LogInformation("Successfully sent overdue notification for loan {LoanId}", loan.Id);
            }
            else
            {
                notification.MarkAsFailed("Email service unavailable");
                failed++;
                _logger.LogWarning("Failed to send overdue notification for loan {LoanId}", loan.Id);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        _logger.LogInformation("Completed overdue notifications check. Processed: {Total}, Sent: {Sent}, Failed: {Failed}",
            totalProcessed, successfullySent, failed);

        return new SendOverdueNotificationsResult(totalProcessed, successfullySent, failed);
    }
}