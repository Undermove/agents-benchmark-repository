namespace LibraryLending.Domain.Entities;

public class ReservationHistory
{
    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public Guid PatronId { get; private set; }
    public Guid? ReservationId { get; private set; }
    public Guid? HoldId { get; private set; }
    public ReservationEventType EventType { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string? Details { get; private set; }

    // Navigation properties
    public Book Book { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;
    public BookReservation? Reservation { get; private set; }
    public Hold? Hold { get; private set; }

    // EF Core constructor
    private ReservationHistory() { }

    public ReservationHistory(
        Guid bookId, 
        Guid patronId, 
        ReservationEventType eventType, 
        Guid? reservationId = null, 
        Guid? holdId = null, 
        string? details = null)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        PatronId = patronId;
        ReservationId = reservationId;
        HoldId = holdId;
        EventType = eventType;
        OccurredAt = DateTime.UtcNow;
        Details = details;
    }
}

public enum ReservationEventType
{
    ReservationCreated,
    ReservationCancelled,
    HoldGranted,
    HoldClaimed,
    HoldExpired,
    HoldTransferred
}