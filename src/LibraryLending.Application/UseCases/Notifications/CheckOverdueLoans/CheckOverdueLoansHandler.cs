using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

public class CheckOverdueLoansHandler : IRequestHandler<CheckOverdueLoansCommand, CheckOverdueLoansResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationRepository _notificationRepository;

    public CheckOverdueLoansHandler(
        ILoanRepository loanRepository,
        INotificationRepository notificationRepository)
    {
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
    }

    public async Task<CheckOverdueLoansResult> Handle(CheckOverdueLoansCommand request, CancellationToken cancellationToken)
    {
        var overdueLoans = await GetOverdueLoansAsync(cancellationToken);
        var notificationsCreated = 0;

        foreach (var loan in overdueLoans)
        {
            var notificationExists = await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken);
            
            if (!notificationExists)
            {
                var notification = CreateOverdueNotification(loan);
                await _notificationRepository.AddAsync(notification, cancellationToken);
                notificationsCreated++;
            }
        }

        if (notificationsCreated > 0)
        {
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return new CheckOverdueLoansResult(overdueLoans.Count, notificationsCreated);
    }

    private async Task<List<Loan>> GetOverdueLoansAsync(CancellationToken cancellationToken)
    {
        var loans = new List<Loan>();
        
        // This is a simplified implementation. In a real scenario, you'd implement
        // a more efficient method in the repository to get overdue loans directly
        var allActiveLoans = await GetAllActiveLoansAsync(cancellationToken);
        
        foreach (var loan in allActiveLoans)
        {
            if (loan.IsOverdue)
            {
                loans.Add(loan);
            }
        }

        return loans;
    }

    private async Task<List<Loan>> GetAllActiveLoansAsync(CancellationToken cancellationToken)
    {
        var loans = await _loanRepository.GetAllActiveLoansAsync(cancellationToken);
        return loans.ToList();
    }

    private Notification CreateOverdueNotification(Loan loan)
    {
        var subject = "Overdue Book Reminder";
        var body = $"Dear {loan.Patron.FullName},\n\n" +
                   $"This is a reminder that the book \"{loan.Book.Title}\" was due on {loan.DueAt:yyyy-MM-dd} " +
                   $"and is now overdue.\n\n" +
                   $"Please return the book as soon as possible.\n\n" +
                   $"Thank you,\nLibrary Management System";

        return new Notification(loan.Id, loan.PatronId, loan.Patron.Email.Value, subject, body);
    }
}