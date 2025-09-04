using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

/// <summary>
/// Handler for checking overdue loans and creating notifications.
/// </summary>
public class CheckOverdueLoansHandler : IRequestHandler<CheckOverdueLoansCommand, CheckOverdueLoansResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationRepository _notificationRepository;

    public CheckOverdueLoansHandler(
        ILoanRepository loanRepository,
        INotificationRepository notificationRepository)
    {
        _loanRepository = loanRepository ?? throw new ArgumentNullException(nameof(loanRepository));
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
    }

    public async Task<CheckOverdueLoansResult> Handle(CheckOverdueLoansCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Get all active (unreturned) loans
            var activeLoans = await _loanRepository.GetActiveLoansAsync(cancellationToken);
            
            var overdueLoans = activeLoans.Where(loan => loan.IsOverdue).ToList();

            int notificationsCreated = 0;

            foreach (var loan in overdueLoans)
            {
                // Check if notification already exists for this loan
                var existingNotification = await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken);
                if (existingNotification)
                {
                    continue;
                }

                // Create new notification
                var notification = CreateOverdueNotification(loan);
                _notificationRepository.Add(notification);
                notificationsCreated++;
            }

            // Save all new notifications
            if (notificationsCreated > 0)
            {
                await _notificationRepository.SaveChangesAsync(cancellationToken);
            }

            return new CheckOverdueLoansResult(overdueLoans.Count, notificationsCreated);
        }
        catch (Exception)
        {
            throw;
        }
    }

    private Notification CreateOverdueNotification(Loan loan)
    {
        var subject = "Overdue Book Reminder";
        var daysOverdue = (DateTime.UtcNow.Date - loan.DueAt.Date).Days;
        
        var body = $"Dear {loan.Patron.FullName},\n\n" +
                   $"This is a reminder that the book \"{loan.Book.Title}\" was due on {loan.DueAt:yyyy-MM-dd} " +
                   $"and is now {daysOverdue} day{(daysOverdue > 1 ? "s" : "")} overdue.\n\n" +
                   $"Please return the book as soon as possible to avoid any additional fees.\n\n" +
                   $"Thank you,\n" +
                   $"Library Management System";

        return new Notification(loan.Id, loan.Patron.Email, subject, body);
    }
}