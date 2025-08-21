using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

public interface IReservationHistoryRepository
{
    Task<IEnumerable<ReservationHistory>> GetHistoryForBookAsync(Guid bookId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ReservationHistory>> GetHistoryForPatronAsync(Guid patronId, CancellationToken cancellationToken = default);
    Task AddAsync(ReservationHistory history, CancellationToken cancellationToken = default);
}