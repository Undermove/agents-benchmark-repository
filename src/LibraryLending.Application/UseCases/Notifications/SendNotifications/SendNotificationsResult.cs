namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

public record SendNotificationsResult(
    int TotalProcessed,
    int SuccessfulSent,
    int Failed,
    int Retries);