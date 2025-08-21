using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;

public record ProcessOverdueNotificationsCommand : IRequest<ProcessOverdueNotificationsResult>;

public record ProcessOverdueNotificationsResult(
    int ProcessedCount,
    int SuccessfulCount,
    int FailedCount);