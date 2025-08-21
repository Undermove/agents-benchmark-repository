using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Events;

namespace LibraryLending.Domain.Services;

public interface IReservationService
{
    Task<BookReservation> CreateReservationAsync(Guid bookId, Guid patronId, CancellationToken cancellationToken = default);
    Task<Hold?> ProcessBookReturnAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task<Hold?> ProcessExpiredHoldAsync(Guid holdId, CancellationToken cancellationToken = default);
    Task<IEnumerable<IDomainEvent>> GetPendingEventsAsync(CancellationToken cancellationToken = default);
    Task ClearPendingEventsAsync(CancellationToken cancellationToken = default);
}