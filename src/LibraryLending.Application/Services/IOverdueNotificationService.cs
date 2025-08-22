namespace LibraryLending.Application.Services;

public interface IOverdueNotificationService
{
    Task CheckAndSendOverdueNotificationsAsync(CancellationToken cancellationToken = default);
    Task RetryFailedNotificationsAsync(CancellationToken cancellationToken = default);
}