namespace LibraryLending.Domain.Events;

public class HoldExpiredDomainEvent : IDomainEvent
{
    public Guid Id { get; }
    public DateTime OccurredAt { get; }
    public Guid HoldId { get; }
    public Guid BookId { get; }
    public Guid PatronId { get; }

    public HoldExpiredDomainEvent(Guid holdId, Guid bookId, Guid patronId)
    {
        Id = Guid.NewGuid();
        OccurredAt = DateTime.UtcNow;
        HoldId = holdId;
        BookId = bookId;
        PatronId = patronId;
    }
}