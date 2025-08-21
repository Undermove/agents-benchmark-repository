using LibraryLending.Domain.Exceptions;

namespace LibraryLending.Domain.Entities;

public class BookReservation
{
    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public Guid PatronId { get; private set; }
    public DateTime ReservedAt { get; private set; }
    public int QueuePosition { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public DateTime? FulfilledAt { get; private set; }

    // Navigation properties
    public Book Book { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;

    // EF Core constructor
    private BookReservation() { }

    public BookReservation(Guid bookId, Guid patronId, int queuePosition)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        PatronId = patronId;
        ReservedAt = DateTime.UtcNow;
        QueuePosition = queuePosition;
        Status = ReservationStatus.Active;
    }

    public void Cancel()
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException($"Cannot cancel reservation with status {Status}");

        Status = ReservationStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
    }

    public void Fulfill()
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException($"Cannot fulfill reservation with status {Status}");

        Status = ReservationStatus.Fulfilled;
        FulfilledAt = DateTime.UtcNow;
    }

    public void UpdateQueuePosition(int newPosition)
    {
        if (Status != ReservationStatus.Active)
            throw new InvalidOperationException($"Cannot update queue position for reservation with status {Status}");

        QueuePosition = newPosition;
    }

    public bool IsActive => Status == ReservationStatus.Active;
}

public enum ReservationStatus
{
    Active,
    Fulfilled,
    Cancelled
}