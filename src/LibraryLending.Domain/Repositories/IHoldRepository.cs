using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface IHoldRepository
{
    Task<Hold?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Hold?> GetActiveHoldAsync(Guid patronId, Guid bookId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Hold>> GetExpiredHoldsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Hold>> GetActiveHoldsForPatronAsync(Guid patronId, CancellationToken cancellationToken = default);
    Task AddAsync(Hold hold, CancellationToken cancellationToken = default);
    Task UpdateAsync(Hold hold, CancellationToken cancellationToken = default);
}