namespace LibraryLending.Domain.Entities.Notifications;

public class NotificationDeliveryAttempt
{
    public Guid Id { get; private set; }
    public Guid NotificationId { get; private set; }
    public DateTime AttemptedAt { get; private set; }
    public bool Success { get; private set; }
    public string? ErrorMessage { get; private set; }

    private NotificationDeliveryAttempt() { }

    public NotificationDeliveryAttempt(Guid notificationId, DateTime attemptedAt, bool success, string? errorMessage)
    {
        Id = Guid.NewGuid();
        NotificationId = notificationId;
        AttemptedAt = attemptedAt;
        Success = success;
        ErrorMessage = errorMessage;
    }
}
