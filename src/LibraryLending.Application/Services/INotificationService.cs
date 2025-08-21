using LibraryLending.Domain.Entities;

namespace LibraryLending.Application.Services;

public interface INotificationService
{
    Task<bool> SendOverdueNotificationAsync(Loan loan, Patron patron, CancellationToken cancellationToken = default);
}