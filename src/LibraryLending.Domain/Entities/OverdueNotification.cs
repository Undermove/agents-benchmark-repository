using System;

namespace LibraryLending.Domain.Entities;

public enum OverdueNotificationStatus
{
    Pending = 0,
    Sent = 1
}

public class OverdueNotification
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public Guid PatronId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public OverdueNotificationStatus Status { get; private set; }
    public DateTime? SentAt { get; private set; }

    public int AttemptCount { get; private set; }
    public DateTime? LastAttemptAt { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }

    // EF constructor
    private OverdueNotification() { }

    public OverdueNotification(Guid loanId, Guid patronId, DateTime createdAtUtc)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        PatronId = patronId;
        CreatedAt = createdAtUtc;
        Status = OverdueNotificationStatus.Pending;
        AttemptCount = 0;
        LastAttemptAt = null;
        NextAttemptAt = createdAtUtc; // ready to send immediately
    }

    public void MarkSent(DateTime sentAtUtc)
    {
        Status = OverdueNotificationStatus.Sent;
        SentAt = sentAtUtc;
        NextAttemptAt = null;
    }

    public void RecordAttempt(DateTime attemptAtUtc, TimeSpan backoff)
    {
        AttemptCount += 1;
        LastAttemptAt = attemptAtUtc;
        NextAttemptAt = attemptAtUtc.Add(backoff);
    }
}
