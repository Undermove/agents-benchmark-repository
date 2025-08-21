using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

public class HoldRepository : IHoldRepository
{
    private readonly LibraryDbContext _context;

    public HoldRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<Hold?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Holds
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
    }

    public async Task<Hold?> GetActiveHoldAsync(Guid patronId, Guid bookId, CancellationToken cancellationToken = default)
    {
        return await _context.Holds
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .FirstOrDefaultAsync(h => h.PatronId == patronId && h.BookId == bookId && h.Status == HoldStatus.Active, cancellationToken);
    }

    public async Task<IEnumerable<Hold>> GetExpiredHoldsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Holds
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .Where(h => h.Status == HoldStatus.Active && h.ExpiresAt <= now)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Hold>> GetActiveHoldsForPatronAsync(Guid patronId, CancellationToken cancellationToken = default)
    {
        return await _context.Holds
            .Include(h => h.Book)
            .Include(h => h.Patron)
            .Include(h => h.Reservation)
            .Where(h => h.PatronId == patronId && h.Status == HoldStatus.Active)
            .OrderBy(h => h.ExpiresAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Hold hold, CancellationToken cancellationToken = default)
    {
        await _context.Holds.AddAsync(hold, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Hold hold, CancellationToken cancellationToken = default)
    {
        _context.Holds.Update(hold);
        await _context.SaveChangesAsync(cancellationToken);
    }
}