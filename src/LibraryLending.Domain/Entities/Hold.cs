using LibraryLending.Domain.Exceptions;

namespace LibraryLending.Domain.Entities;

public class Hold
{
    public Guid Id { get; private set; }
    public Guid BookId { get; private set; }
    public Guid PatronId { get; private set; }
    public Guid? ReservationId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public HoldStatus Status { get; private set; }
    public DateTime? ClaimedAt { get; private set; }
    public DateTime? ExpiredAt { get; private set; }

    // Navigation properties
    public Book Book { get; private set; } = null!;
    public Patron Patron { get; private set; } = null!;
    public BookReservation? Reservation { get; private set; }

    // EF Core constructor
    private Hold() { }

    public Hold(Guid bookId, Guid patronId, Guid? reservationId = null, int holdDurationHours = 24)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        PatronId = patronId;
        ReservationId = reservationId;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddHours(holdDurationHours);
        Status = HoldStatus.Active;
    }

    public void Claim()
    {
        if (Status != HoldStatus.Active)
            throw new HoldNotActiveException(Id);

        if (DateTime.UtcNow > ExpiresAt)
            throw new HoldExpiredException(Id);

        Status = HoldStatus.Claimed;
        ClaimedAt = DateTime.UtcNow;
    }

    public void Expire()
    {
        if (Status != HoldStatus.Active)
            throw new InvalidOperationException($"Cannot expire hold with status {Status}");

        Status = HoldStatus.Expired;
        ExpiredAt = DateTime.UtcNow;
    }

    public bool IsActive => Status == HoldStatus.Active && DateTime.UtcNow <= ExpiresAt;
    public bool IsExpired => Status == HoldStatus.Expired || DateTime.UtcNow > ExpiresAt;
}

public enum HoldStatus
{
    Active,
    Claimed,
    Expired
}