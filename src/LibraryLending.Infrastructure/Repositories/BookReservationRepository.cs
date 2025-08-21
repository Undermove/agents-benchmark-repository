using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

public class BookReservationRepository : IBookReservationRepository
{
    private readonly LibraryDbContext _context;

    public BookReservationRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<BookReservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.BookReservations
            .Include(r => r.Book)
            .Include(r => r.Patron)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<BookReservation>> GetActiveReservationsForBookAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        return await _context.BookReservations
            .Include(r => r.Book)
            .Include(r => r.Patron)
            .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Active)
            .OrderBy(r => r.QueuePosition)
            .ToListAsync(cancellationToken);
    }

    public async Task<BookReservation?> GetActiveReservationAsync(Guid patronId, Guid bookId, CancellationToken cancellationToken = default)
    {
        return await _context.BookReservations
            .Include(r => r.Book)
            .Include(r => r.Patron)
            .FirstOrDefaultAsync(r => r.PatronId == patronId && r.BookId == bookId && r.Status == ReservationStatus.Active, cancellationToken);
    }

    public async Task<IEnumerable<BookReservation>> GetActiveReservationsForPatronAsync(Guid patronId, CancellationToken cancellationToken = default)
    {
        return await _context.BookReservations
            .Include(r => r.Book)
            .Include(r => r.Patron)
            .Where(r => r.PatronId == patronId && r.Status == ReservationStatus.Active)
            .OrderBy(r => r.ReservedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetQueuePositionAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var maxPosition = await _context.BookReservations
            .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Active)
            .MaxAsync(r => (int?)r.QueuePosition, cancellationToken);

        return maxPosition ?? 0;
    }

    public async Task AddAsync(BookReservation reservation, CancellationToken cancellationToken = default)
    {
        await _context.BookReservations.AddAsync(reservation, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BookReservation reservation, CancellationToken cancellationToken = default)
    {
        _context.BookReservations.Update(reservation);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateQueuePositionsAsync(Guid bookId, CancellationToken cancellationToken = default)
    {
        var activeReservations = await _context.BookReservations
            .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Active)
            .OrderBy(r => r.QueuePosition)
            .ToListAsync(cancellationToken);

        for (int i = 0; i < activeReservations.Count; i++)
        {
            activeReservations[i].UpdateQueuePosition(i + 1);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}