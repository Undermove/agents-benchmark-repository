namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

public record SendNotificationsResult(int Sent, int Failed, int Total);