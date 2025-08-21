using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;

public class ProcessOverdueNotificationsHandler : IRequestHandler<ProcessOverdueNotificationsCommand>
{
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationHistoryRepository _notificationHistoryRepository;
    private readonly INotificationService _notificationService;

    public ProcessOverdueNotificationsHandler(
        ILoanRepository loanRepository,
        INotificationHistoryRepository notificationHistoryRepository,
        INotificationService notificationService)
    {
        _loanRepository = loanRepository;
        _notificationHistoryRepository = notificationHistoryRepository;
        _notificationService = notificationService;
    }

    public async Task Handle(ProcessOverdueNotificationsCommand request, CancellationToken cancellationToken)
    {
        var overdueLoans = await _loanRepository.GetOverdueLoansAsync(cancellationToken);

        foreach (var loan in overdueLoans)
        {
            var existingNotification = await _notificationHistoryRepository.GetByLoanIdAsync(loan.Id, cancellationToken);
            
            if (existingNotification != null && existingNotification.IsDelivered)
                continue;

            if (existingNotification == null)
            {
                existingNotification = new NotificationHistory(loan.Id, loan.PatronId);
                await _notificationHistoryRepository.AddAsync(existingNotification, cancellationToken);
            }

            try
            {
                var success = await _notificationService.SendOverdueNotificationAsync(
                    loan.Patron.Email.Value,
                    loan.Patron.FullName,
                    loan.Book.Title,
                    loan.DueAt,
                    cancellationToken);

                if (success)
                {
                    existingNotification.MarkAsDelivered();
                }
                else
                {
                    existingNotification.MarkAsFailed("Notification service returned false");
                }
            }
            catch (Exception ex)
            {
                existingNotification.MarkAsFailed($"Exception: {ex.Message}");
            }

            await _notificationHistoryRepository.UpdateAsync(existingNotification, cancellationToken);
        }
    }
}