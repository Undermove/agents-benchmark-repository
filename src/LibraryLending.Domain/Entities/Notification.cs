using LibraryLending.Domain.Exceptions;

namespace LibraryLending.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public string Email { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public NotificationStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime? NextRetryAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? LastError { get; private set; }

    // Navigation property
    public Loan Loan { get; private set; } = null!;

    // EF Core constructor
    private Notification() { }

    public Notification(Guid loanId, string email, string subject, string body)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        Email = email ?? throw new ArgumentNullException(nameof(email));
        Subject = subject ?? throw new ArgumentNullException(nameof(subject));
        Body = body ?? throw new ArgumentNullException(nameof(body));
        Status = NotificationStatus.Pending;
        AttemptCount = 0;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkAsSent()
    {
        if (Status == NotificationStatus.Sent)
            throw new NotificationAlreadySentException();

        if (Status == NotificationStatus.Cancelled)
            throw new NotificationCancelledException("mark as sent");

        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        NextRetryAt = null;
        LastError = null;
    }

    public void MarkAsFailed(string error)
    {
        if (Status == NotificationStatus.Sent)
            throw new NotificationCancelledException("mark as failed");

        if (Status == NotificationStatus.Cancelled)
            throw new NotificationCancelledException("mark as failed");

        AttemptCount++;
        Status = NotificationStatus.Failed;
        LastError = error;

        // Calculate next retry time using exponential backoff
        // 30 min → 1h → 2h → 4h → 8h
        var retryDelayMinutes = AttemptCount switch
        {
            1 => 30,
            2 => 60,
            3 => 120,
            4 => 240,
            5 => 480,
            _ => 0 // No more retries after 5 attempts
        };

        NextRetryAt = retryDelayMinutes > 0 ? DateTime.UtcNow.AddMinutes(retryDelayMinutes) : null;
    }

    public void Cancel()
    {
        if (Status == NotificationStatus.Sent)
            throw new NotificationCancelledException("cancel");

        Status = NotificationStatus.Cancelled;
        NextRetryAt = null;
    }

    public bool CanRetry => Status == NotificationStatus.Failed 
                           && AttemptCount < 5 
                           && NextRetryAt.HasValue 
                           && NextRetryAt.Value <= DateTime.UtcNow;

    public bool IsRetryable => Status == NotificationStatus.Failed 
                              && AttemptCount < 5 
                              && NextRetryAt.HasValue;
}

public enum NotificationStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2,
    Cancelled = 3
}