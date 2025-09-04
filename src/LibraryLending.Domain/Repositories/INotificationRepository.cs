using LibraryLending.Domain.Entities.Notifications;

namespace LibraryLending.Domain.Repositories;

public interface INotificationRepository
{
    Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task<OverdueNotification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task AddAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task<IEnumerable<OverdueNotification>> GetPendingAsync(int maxCount, CancellationToken cancellationToken = default);
    Task AddAttemptAsync(NotificationDeliveryAttempt attempt, CancellationToken cancellationToken = default);
}
