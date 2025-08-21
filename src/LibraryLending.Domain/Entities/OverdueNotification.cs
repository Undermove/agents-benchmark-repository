namespace LibraryLending.Domain.Entities;

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed
}

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public string Email { get; private set; }
    public NotificationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? FailureReason { get; private set; }
    public int RetryCount { get; private set; }

    public Loan Loan { get; private set; } = null!;

    private OverdueNotification() 
    { 
        Email = string.Empty;
    }

    public OverdueNotification(Guid loanId, string email)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        Email = email ?? throw new ArgumentNullException(nameof(email));
        Status = NotificationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        RetryCount = 0;
    }

    public void MarkAsSent()
    {
        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        FailureReason = null;
    }

    public void MarkAsFailed(string reason)
    {
        Status = NotificationStatus.Failed;
        FailureReason = reason;
        RetryCount++;
    }

    public void ResetForRetry()
    {
        Status = NotificationStatus.Pending;
        FailureReason = null;
    }

    public bool CanRetry(int maxRetries = 3)
    {
        return Status == NotificationStatus.Failed && RetryCount < maxRetries;
    }
}