using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

public class ReservationHistoryRepository : IReservationHistoryRepository
{
    private readonly LibraryDbContext _context;

    public ReservationHistoryRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ReservationHistory>> GetHistoryForBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return await _context.ReservationHistory
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .Include(h => h.Hold)
            .Where(h => h.BookId == bookId)
            .OrderByDescending(h => h.OccurredAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ReservationHistory>> GetHistoryForPatronAsync(Guid patronId, CancellationToken cancellationToken = default)
    {
        return await _context.ReservationHistory
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .Include(h => h.Hold)
            .Where(h => h.PatronId == patronId)
            .OrderByDescending(h => h.OccurredAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ReservationHistory history, CancellationToken cancellationToken = default)
    {
        await _context.ReservationHistory.AddAsync(history, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}