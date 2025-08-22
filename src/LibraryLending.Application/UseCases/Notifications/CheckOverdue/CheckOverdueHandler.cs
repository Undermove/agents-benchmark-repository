using LibraryLending.Application.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdue;

public class CheckOverdueHandler : IRequestHandler<CheckOverdueCommand, CheckOverdueResult>
{
    private readonly IOverdueNotificationService _notificationService;

    public CheckOverdueHandler(IOverdueNotificationService notificationService)
    {
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
    }

    public async Task<CheckOverdueResult> Handle(CheckOverdueCommand request, CancellationToken cancellationToken)
    {
        await _notificationService.CheckAndSendOverdueNotificationsAsync(cancellationToken);
        
        return new CheckOverdueResult
        {
            ProcessedLoans = 0,
            NotificationsSent = 0,
            NotificationsFailed = 0
        };
    }
}