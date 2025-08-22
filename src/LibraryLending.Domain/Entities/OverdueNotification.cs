namespace LibraryLending.Domain.Entities;

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public NotificationStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int RetryCount { get; private set; }
    public DateTime? NextRetryAt { get; private set; }

    // Navigation properties
    public Loan Loan { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;

    // EF Core constructor
    private OverdueNotification() { }

    public OverdueNotification(Guid loanId, Guid patronId)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        CreatedAt = DateTime.UtcNow;
        Status = NotificationStatus.Pending;
        RetryCount = 0;
    }

    public void MarkAsSent()
    {
        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        ErrorMessage = null;
        NextRetryAt = null;
    }

    public void MarkAsFailed(string errorMessage)
    {
        Status = NotificationStatus.Failed;
        ErrorMessage = errorMessage;
        RetryCount++;
        
        // Exponential backoff: 1 hour, 2 hours, 4 hours, 8 hours, then 24 hours
        var delayHours = RetryCount switch
        {
            1 => 1,
            2 => 2,
            3 => 4,
            4 => 8,
            _ => 24
        };
        
        NextRetryAt = DateTime.UtcNow.AddHours(delayHours);
    }

    public bool CanRetry => Status == NotificationStatus.Failed && 
                           NextRetryAt.HasValue && 
                           DateTime.UtcNow >= NextRetryAt.Value;

    public bool IsSent => Status == NotificationStatus.Sent;

    // For testing purposes only
    internal void SetNextRetryAt(DateTime? nextRetryAt)
    {
        NextRetryAt = nextRetryAt;
    }
}

public enum NotificationStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}