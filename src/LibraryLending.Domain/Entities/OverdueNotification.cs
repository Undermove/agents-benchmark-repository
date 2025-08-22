namespace LibraryLending.Domain.Entities;

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed,
    PendingRetry
}

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public string RecipientEmail { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int RetryCount { get; private set; }
    public DateTime? NextRetryAt { get; private set; }

    // Navigation properties
    public Loan Loan { get; private set; } = null!;

    private OverdueNotification() { }

    public OverdueNotification(Guid loanId, string recipientEmail)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        RecipientEmail = recipientEmail ?? throw new ArgumentNullException(nameof(recipientEmail));
        Status = NotificationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        RetryCount = 0;
    }

    public void MarkAsSent(DateTime sentAt)
    {
        Status = NotificationStatus.Sent;
        SentAt = sentAt;
        ErrorMessage = null;
        NextRetryAt = null;
    }

    public void MarkAsFailed(string errorMessage)
    {
        Status = NotificationStatus.Failed;
        ErrorMessage = errorMessage ?? throw new ArgumentNullException(nameof(errorMessage));
        RetryCount++;
        CalculateNextRetry();
    }

    public void MarkForRetry()
    {
        Status = NotificationStatus.PendingRetry;
        RetryCount++;
        CalculateNextRetry();
    }

    public bool CanRetry(int maxRetryCount = 5) => RetryCount < maxRetryCount;

    public bool IsReadyForRetry() => Status == NotificationStatus.PendingRetry 
                                    && NextRetryAt.HasValue 
                                    && DateTime.UtcNow >= NextRetryAt.Value;

    private void CalculateNextRetry()
    {
        var delayMinutes = Math.Min(Math.Pow(2, RetryCount), 240);
        NextRetryAt = DateTime.UtcNow.AddMinutes(delayMinutes);
    }
}