using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

public class NotificationHistoryRepository : INotificationHistoryRepository
{
    private readonly LibraryDbContext _context;

    public NotificationHistoryRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<NotificationHistory?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.NotificationHistories
            .FirstOrDefaultAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public async Task<IEnumerable<NotificationHistory>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.NotificationHistories
            .Where(n => !n.IsDelivered)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(NotificationHistory notification, CancellationToken cancellationToken = default)
    {
        await _context.NotificationHistories.AddAsync(notification, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(NotificationHistory notification, CancellationToken cancellationToken = default)
    {
        _context.NotificationHistories.Update(notification);
        await _context.SaveChangesAsync(cancellationToken);
    }
}