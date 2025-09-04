using LibraryLending.Domain.Entities;

namespace LibraryLending.Application.Services;

public interface IEmailSender
{
    Task SendOverdueNoticeAsync(Patron patron, Book book, Loan loan, CancellationToken cancellationToken = default);
}
