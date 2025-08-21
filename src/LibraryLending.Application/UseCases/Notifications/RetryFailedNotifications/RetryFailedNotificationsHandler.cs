using LibraryLending.Application.Services;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;

public class RetryFailedNotificationsHandler : IRequestHandler<RetryFailedNotificationsCommand>
{
    private readonly INotificationHistoryRepository _notificationHistoryRepository;
    private readonly INotificationService _notificationService;
    private const int MaxRetryAttempts = 3;

    public RetryFailedNotificationsHandler(
        INotificationHistoryRepository notificationHistoryRepository,
        INotificationService notificationService)
    {
        _notificationHistoryRepository = notificationHistoryRepository;
        _notificationService = notificationService;
    }

    public async Task Handle(RetryFailedNotificationsCommand request, CancellationToken cancellationToken)
    {
        var pendingNotifications = await _notificationHistoryRepository.GetPendingNotificationsAsync(cancellationToken);

        foreach (var notification in pendingNotifications.Where(n => n.RetryCount < MaxRetryAttempts))
        {
            try
            {
                var success = await _notificationService.SendOverdueNotificationAsync(
                    notification.Patron.Email.Value,
                    notification.Patron.FullName,
                    notification.Loan.Book.Title,
                    notification.Loan.DueAt,
                    cancellationToken);

                if (success)
                {
                    notification.MarkAsDelivered();
                }
                else
                {
                    notification.MarkAsFailed("Notification service returned false on retry");
                }
            }
            catch (Exception ex)
            {
                notification.MarkAsFailed($"Retry exception: {ex.Message}");
            }

            await _notificationHistoryRepository.UpdateAsync(notification, cancellationToken);
        }
    }
}