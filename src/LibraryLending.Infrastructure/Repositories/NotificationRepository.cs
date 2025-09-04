using LibraryLending.Domain.Entities.Notifications;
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

    public async Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.OverdueNotifications.AnyAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public async Task<OverdueNotification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default)
    {
        return await _context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == loanId, cancellationToken);
    }

    public async Task AddAsync(OverdueNotification notification, CancellationToken cancellationToken = default)
    {
        _context.OverdueNotifications.Add(notification);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(OverdueNotification notification, CancellationToken cancellationToken = default)
    {
        _context.OverdueNotifications.Update(notification);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<OverdueNotification>> GetPendingAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        return await _context.OverdueNotifications
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .Take(maxCount)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAttemptAsync(NotificationDeliveryAttempt attempt, CancellationToken cancellationToken = default)
    {
        _context.NotificationDeliveryAttempts.Add(attempt);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
