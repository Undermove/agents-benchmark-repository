using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface IOverdueNotificationRepository
{
    Task<OverdueNotification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<OverdueNotification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task<List<OverdueNotification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default);
    Task<List<OverdueNotification>> GetFailedNotificationsForRetryAsync(CancellationToken cancellationToken = default);
    Task AddAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default);
}