using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

public class CheckOverdueLoansHandler : IRequestHandler<CheckOverdueLoansCommand, CheckOverdueLoansResult>
{
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly ILogger<CheckOverdueLoansHandler> _logger;

    public CheckOverdueLoansHandler(
        ILoanRepository loanRepository,
        INotificationRepository notificationRepository,
        ILogger<CheckOverdueLoansHandler> logger)
    {
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
        _logger = logger;
    }

    public async Task<CheckOverdueLoansResult> Handle(CheckOverdueLoansCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting overdue loans check");

        // Get all active loans (not returned)
        var activeLoans = await _loanRepository.GetAllActiveLoansAsync(cancellationToken);
        
        // Filter overdue loans
        var overdueLoans = activeLoans.Where(loan => loan.IsOverdue).ToList();
        
        _logger.LogInformation("Found {TotalOverdueLoans} overdue loans", overdueLoans.Count);

        var newNotificationsCreated = 0;
        var existingNotifications = 0;

        foreach (var loan in overdueLoans)
        {
            // Check if notification already exists for this loan
            var notificationExists = await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken);
            
            if (!notificationExists)
            {
                // Create new notification
                var notification = CreateOverdueNotification(loan);
                await _notificationRepository.AddAsync(notification, cancellationToken);
                newNotificationsCreated++;
                
                _logger.LogInformation("Created notification for loan {LoanId} to patron {PatronEmail}", 
                    loan.Id, loan.Patron.Email);
            }
            else
            {
                existingNotifications++;
                _logger.LogDebug("Notification already exists for loan {LoanId}", loan.Id);
            }
        }

        if (newNotificationsCreated > 0)
        {
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Overdue loans check completed. Created {NewNotifications} new notifications, {ExistingNotifications} already exist",
            newNotificationsCreated, existingNotifications);

        return new CheckOverdueLoansResult(
            TotalOverdueLoans: overdueLoans.Count,
            NewNotificationsCreated: newNotificationsCreated,
            ExistingNotifications: existingNotifications);
    }

    private Notification CreateOverdueNotification(Loan loan)
    {
        var subject = "Overdue Book Reminder";
        var body = $"Dear {loan.Patron.FullName},\n\n" +
                   $"This is a reminder that the book \"{loan.Book.Title}\" was due on {loan.DueAt:yyyy-MM-dd} " +
                   $"and is now overdue.\n\n" +
                   $"Please return the book as soon as possible.\n\n" +
                   $"Thank you,\nLibrary Management System";

        return new Notification(loan.Id, loan.Patron.Email, subject, body);
    }
}