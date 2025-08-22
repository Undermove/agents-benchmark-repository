using LibraryLending.Domain.Exceptions;

namespace LibraryLending.Domain.Entities;

public class Notification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastErrorMessage { get; private set; }
    public DateTime? NextRetryAt { get; private set; }

    // Navigation properties
    public Loan Loan { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;

    // EF Core constructor
    private Notification() { }

    public Notification(Guid loanId, Guid patronId, string email, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be null or empty.", nameof(email));
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Subject cannot be null or empty.", nameof(subject));
        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Body cannot be null or empty.", nameof(body));

        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        Email = email.Trim();
        Subject = subject.Trim();
        Body = body.Trim();
        Status = NotificationStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        AttemptCount = 0;
    }

    public void MarkAsSent()
    {
        if (Status == NotificationStatus.Sent)
            throw new DomainException("Notification is already marked as sent.");

        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
        LastErrorMessage = null;
        NextRetryAt = null;
    }

    public void MarkAsFailed(string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(errorMessage))
            throw new ArgumentException("Error message cannot be null or empty.", nameof(errorMessage));

        AttemptCount++;
        LastErrorMessage = errorMessage;
        
        if (AttemptCount >= 5) // Max retry attempts
        {
            Status = NotificationStatus.Failed;
            NextRetryAt = null;
        }
        else
        {
            Status = NotificationStatus.Pending;
            // Exponential backoff: 2^attempt minutes
            var delayMinutes = Math.Pow(2, AttemptCount);
            NextRetryAt = DateTime.UtcNow.AddMinutes(delayMinutes);
        }
    }

    public bool CanRetry => Status == NotificationStatus.Pending && 
                           (NextRetryAt == null || NextRetryAt <= DateTime.UtcNow);
}

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed
}