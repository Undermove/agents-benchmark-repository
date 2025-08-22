using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.RetryFailed;

public record RetryFailedNotificationsCommand : IRequest<RetryFailedResult>;

public class RetryFailedResult
{
    public int ProcessedNotifications { get; set; }
    public int SuccessfulRetries { get; set; }
    public int FailedRetries { get; set; }
}