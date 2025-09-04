using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly LibraryDbContext _context;

    public NotificationRepository(LibraryDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetNotificationsForRetryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Where(n => n.Status == NotificationStatus.Failed && 
                       n.AttemptCount < 5 && 
                       n.NextRetryAt.HasValue && 
                       n.NextRetryAt.Value <= now)
            .OrderBy(n => n.NextRetryAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .AnyAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await _context.Notifications.AddAsync(notification, cancellationToken);
    }

    public Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        _context.Notifications.Update(notification);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}