using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessPendingNotifications;

public record ProcessPendingNotificationsCommand : IRequest<ProcessPendingNotificationsResult>;

public record ProcessPendingNotificationsResult(int TotalProcessed, int SuccessfullySent, int Failed);