namespace LibraryLending.Domain.Entities.Notifications;

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public NotificationStatus Status { get; private set; }
    public DateTime? LastAttemptAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? DeliveredAt { get; private set; }

    private OverdueNotification() { }

    public OverdueNotification(Guid loanId, Guid patronId)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        CreatedAt = DateTime.UtcNow;
        Status = NotificationStatus.Pending;
        LastAttemptAt = null;
        Attempts = 0;
        DeliveredAt = null;
    }

    public void MarkAttempt(DateTime attemptedAtUtc)
    {
        LastAttemptAt = attemptedAtUtc;
        Attempts++;
    }

    public void MarkSent(DateTime deliveredAtUtc)
    {
        Status = NotificationStatus.Sent;
        DeliveredAt = deliveredAtUtc;
    }

    public bool IsPending => Status == NotificationStatus.Pending;
}
