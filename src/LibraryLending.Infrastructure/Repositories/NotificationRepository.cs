using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryLending.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for managing notification entities using Entity Framework Core.
/// </summary>
public class NotificationRepository : INotificationRepository
{
    private readonly LibraryDbContext _context;

    public NotificationRepository(LibraryDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Notification>> GetNotificationsForRetryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .Where(n => n.Status == NotificationStatus.Failed 
                       && n.AttemptCount < 5 
                       && n.NextRetryAt.HasValue 
                       && n.NextRetryAt.Value <= now)
            .OrderBy(n => n.NextRetryAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .AnyAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public async Task<Notification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.Notifications
            .Include(n => n.Loan)
                .ThenInclude(l => l.Patron)
            .Include(n => n.Loan)
                .ThenInclude(l => l.Book)
            .FirstOrDefaultAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public void Add(Notification notification)
    {
        _context.Notifications.Add(notification);
    }

    public void Update(Notification notification)
    {
        _context.Notifications.Update(notification);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}