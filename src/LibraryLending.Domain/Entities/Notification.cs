using LibraryLending.Domain.ValueObjects;

namespace LibraryLending.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Email Email { get; private set; } = null!;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? NextRetryAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    // Navigation properties
    public Loan Loan { get; private set; } = null!;

    // EF Core constructor
    private Notification() { }

    public Notification(Guid loanId, Email email, string subject, string body)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        Email = email;
        Subject = subject;
        Body = body;
        Status = NotificationStatus.Pending;
        AttemptCount = 0;
        CreatedAt = DateTime.UtcNow;
        SentAt = null;
        NextRetryAt = null;
        ErrorMessage = null;
    }

    public void MarkAsSent()
    {
        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        NextRetryAt = null;
        ErrorMessage = null;
    }

    public void MarkAsFailed(string errorMessage)
    {
        AttemptCount++;
        Status = NotificationStatus.Failed;
        ErrorMessage = errorMessage;
        
        // Exponential backoff: 30 minutes, 1 hour, 2 hours, 4 hours, 8 hours
        var retryDelayMinutes = Math.Pow(2, AttemptCount - 1) * 30;
        NextRetryAt = DateTime.UtcNow.AddMinutes(retryDelayMinutes);
    }

    public bool CanRetry => Status == NotificationStatus.Failed && 
                           AttemptCount < 5 && 
                           NextRetryAt.HasValue && 
                           DateTime.UtcNow >= NextRetryAt.Value;

    public bool IsPending => Status == NotificationStatus.Pending;
}

public enum NotificationStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}