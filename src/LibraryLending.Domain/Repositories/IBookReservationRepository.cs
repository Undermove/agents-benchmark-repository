using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface IBookReservationRepository
{
    Task<BookReservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<BookReservation>> GetActiveReservationsForBookAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task<BookReservation?> GetActiveReservationAsync(Guid patronId, Guid bookId, CancellationToken cancellationToken = default);
    Task<IEnumerable<BookReservation>> GetActiveReservationsForPatronAsync(Guid patronId, CancellationToken cancellationToken = default);
    Task<int> GetQueuePositionAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task AddAsync(BookReservation reservation, CancellationToken cancellationToken = default);
    Task UpdateAsync(BookReservation reservation, CancellationToken cancellationToken = default);
    Task UpdateQueuePositionsAsync(Guid bookId, CancellationToken cancellationToken = default);
}