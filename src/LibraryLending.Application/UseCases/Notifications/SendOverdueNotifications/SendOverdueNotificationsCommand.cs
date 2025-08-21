using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.SendOverdueNotifications;

public record SendOverdueNotificationsCommand : IRequest<SendOverdueNotificationsResult>;

public record SendOverdueNotificationsResult(int TotalProcessed, int SuccessfullySent, int Failed);