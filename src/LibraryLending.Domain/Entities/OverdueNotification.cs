namespace LibraryLending.Domain.Entities;

public enum NotificationStatus
{
    Pending = 0,
    Delivered = 1
}

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public NotificationStatus Status { get; private set; }
    public DateTime? DeliveredAtUtc { get; private set; }

    // Navigation
    public Loan Loan { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;

    private OverdueNotification() { }

    public OverdueNotification(Guid loanId, Guid patronId)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        CreatedAtUtc = DateTime.UtcNow;
        Status = NotificationStatus.Pending;
    }

    public void MarkDelivered(DateTime atUtc)
    {
        Status = NotificationStatus.Delivered;
        DeliveredAtUtc = atUtc;
    }
}
