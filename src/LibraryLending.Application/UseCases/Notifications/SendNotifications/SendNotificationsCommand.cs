using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

/// <summary>
/// Command to send pending notifications via email.
/// </summary>
public record SendNotificationsCommand() : IRequest<SendNotificationsResult>;

/// <summary>
/// Result of sending notifications operation.
/// </summary>
public record SendNotificationsResult(
    int NotificationsSent,
    int NotificationsFailed);