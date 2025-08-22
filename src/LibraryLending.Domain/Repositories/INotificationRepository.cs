using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface INotificationRepository
{
    Task<IReadOnlyList<Notification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetNotificationsForRetryAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}