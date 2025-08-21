namespace LibraryLending.Domain.Entities;

public class NotificationHistory
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool IsDelivered { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public string? FailureReason { get; private set; }
    public int RetryCount { get; private set; }

    public Loan Loan { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;

    private NotificationHistory() { }

    public NotificationHistory(Guid loanId, Guid patronId)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        CreatedAt = DateTime.UtcNow;
        IsDelivered = false;
        RetryCount = 0;
    }

    public void MarkAsDelivered()
    {
        IsDelivered = true;
        DeliveredAt = DateTime.UtcNow;
        FailureReason = null;
    }

    public void MarkAsFailed(string reason)
    {
        IsDelivered = false;
        FailureReason = reason;
        RetryCount++;
    }
}