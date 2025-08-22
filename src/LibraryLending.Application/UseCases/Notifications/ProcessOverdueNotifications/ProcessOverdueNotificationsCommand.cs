using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;

public record ProcessOverdueNotificationsCommand : IRequest<ProcessOverdueNotificationsResult>;

public record ProcessOverdueNotificationsResult
{
    public int ProcessedCount { get; init; }
    public int SuccessfulCount { get; init; }
    public int FailedCount { get; init; }
    public List<string> Errors { get; init; } = new();
}