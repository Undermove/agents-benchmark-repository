using LibraryLending.Domain.Entities.Notifications;
using LibraryLending.Domain.Repositories;
using MediatR;

namespace LibraryLending.Application.UseCases.Overdues.ScanOverdues;

public class ScanOverduesHandler : IRequestHandler<ScanOverduesCommand, int>
{
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationRepository _notificationRepository;

    public ScanOverduesHandler(ILoanRepository loanRepository, INotificationRepository notificationRepository)
    {
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
    }

    public async Task<int> Handle(ScanOverduesCommand request, CancellationToken cancellationToken)
    {
        var asOf = request.AsOfUtc ?? DateTime.UtcNow;
        var overdueLoans = await _loanRepository.GetOverdueActiveLoansAsync(asOf, cancellationToken);

        int created = 0;
        foreach (var loan in overdueLoans)
        {
            // Idempotency: one notification per loan.
            if (await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken))
                continue;

            var notification = new OverdueNotification(loan.Id, loan.PatronId);
            try
            {
                await _notificationRepository.AddAsync(notification, cancellationToken);
                created++;
            }
            catch
            {
                // In case of a race condition with unique index, skip.
            }
        }

        return created;
    }
}
