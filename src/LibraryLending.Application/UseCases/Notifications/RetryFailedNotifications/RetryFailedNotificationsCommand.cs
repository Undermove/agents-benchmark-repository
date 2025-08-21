using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;

public record RetryFailedNotificationsCommand : IRequest<RetryFailedNotificationsResult>;

public record RetryFailedNotificationsResult(int TotalRetried, int SuccessfullySent, int StillFailed);