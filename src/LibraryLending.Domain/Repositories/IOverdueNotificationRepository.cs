using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface IOverdueNotificationRepository
{
    Task<OverdueNotification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default);
    Task AddAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task UpdateAsync(OverdueNotification notification, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OverdueNotification>> GetPendingDueAsync(DateTime utcNow, int take = 100, CancellationToken cancellationToken = default);
}
