using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

public record SendNotificationsCommand() : IRequest<SendNotificationsResult>;