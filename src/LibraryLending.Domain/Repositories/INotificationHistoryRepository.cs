using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface INotificationHistoryRepository
{
    Task<NotificationHistory?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task<IEnumerable<NotificationHistory>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(NotificationHistory notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(NotificationHistory notification, CancellationToken cancellationToken = default);
}