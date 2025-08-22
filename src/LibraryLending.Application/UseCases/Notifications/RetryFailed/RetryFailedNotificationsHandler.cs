using LibraryLending.Application.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.RetryFailed;

public class RetryFailedNotificationsHandler : IRequestHandler<RetryFailedNotificationsCommand, RetryFailedResult>
{
    private readonly IOverdueNotificationService _notificationService;

    public RetryFailedNotificationsHandler(IOverdueNotificationService notificationService)
    {
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
    }

    public async Task<RetryFailedResult> Handle(RetryFailedNotificationsCommand request, CancellationToken cancellationToken)
    {
        await _notificationService.RetryFailedNotificationsAsync(cancellationToken);
        
        return new RetryFailedResult
        {
            ProcessedNotifications = 0,
            SuccessfulRetries = 0,
            FailedRetries = 0
        };
    }
}