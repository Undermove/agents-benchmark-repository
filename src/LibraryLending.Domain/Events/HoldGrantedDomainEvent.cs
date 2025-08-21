namespace LibraryLending.Domain.Events;

public class HoldGrantedDomainEvent : IDomainEvent
{
    public Guid Id { get; }
    public DateTime OccurredAt { get; }
    public Guid HoldId { get; }
    public Guid BookId { get; }
    public Guid PatronId { get; }
    public Guid? ReservationId { get; }

    public HoldGrantedDomainEvent(Guid holdId, Guid bookId, Guid patronId, Guid? reservationId = null)
    {
        Id = Guid.NewGuid();
        OccurredAt = DateTime.UtcNow;
        HoldId = holdId;
        BookId = bookId;
        PatronId = patronId;
        ReservationId = reservationId;
    }
}