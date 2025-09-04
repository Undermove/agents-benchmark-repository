using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities.Notifications;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Overdues.ProcessQueue;

public class ProcessNotificationQueueHandler : IRequestHandler<ProcessNotificationQueueCommand, int>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IEmailSender _emailSender;

    public ProcessNotificationQueueHandler(
        INotificationRepository notificationRepository,
        ILoanRepository loanRepository,
        IEmailSender emailSender)
    {
        _notificationRepository = notificationRepository;
        _loanRepository = loanRepository;
        _emailSender = emailSender;
    }

    public async Task<int> Handle(ProcessNotificationQueueCommand request, CancellationToken cancellationToken)
    {
        var pending = await _notificationRepository.GetPendingAsync(request.MaxBatchSize, cancellationToken);
        int successCount = 0;

        foreach (var notification in pending)
        {
            var loan = await _loanRepository.GetByIdAsync(notification.LoanId, cancellationToken);
            if (loan is null || loan.Patron is null || loan.Book is null)
            {
                // If related data missing, record failed attempt and continue.
                var attemptMissing = new NotificationDeliveryAttempt(notification.Id, DateTime.UtcNow, false, "Related data missing");
                notification.MarkAttempt(DateTime.UtcNow);
                await _notificationRepository.AddAttemptAsync(attemptMissing, cancellationToken);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                continue;
            }

            try
            {
                await _emailSender.SendOverdueNoticeAsync(loan.Patron, loan.Book, loan, cancellationToken);

                var deliveredAt = DateTime.UtcNow;
                notification.MarkAttempt(deliveredAt);
                notification.MarkSent(deliveredAt);

                var attempt = new NotificationDeliveryAttempt(notification.Id, deliveredAt, true, null);
                await _notificationRepository.AddAttemptAsync(attempt, cancellationToken);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                successCount++;
            }
            catch (Exception ex)
            {
                // Keep as Pending for retry, record attempt
                var now = DateTime.UtcNow;
                notification.MarkAttempt(now);

                var attempt = new NotificationDeliveryAttempt(notification.Id, now, false, ex.Message);
                await _notificationRepository.AddAttemptAsync(attempt, cancellationToken);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
            }
        }

        return successCount;
    }
}
