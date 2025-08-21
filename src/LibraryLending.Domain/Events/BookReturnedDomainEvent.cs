namespace LibraryLending.Domain.Events;

public class BookReturnedDomainEvent : IDomainEvent
{
    public Guid Id { get; }
    public DateTime OccurredAt { get; }
    public Guid BookId { get; }
    public Guid PatronId { get; }
    public Guid LoanId { get; }

    public BookReturnedDomainEvent(Guid bookId, Guid patronId, Guid loanId)
    {
        Id = Guid.NewGuid();
        OccurredAt = DateTime.UtcNow;
        BookId = bookId;
        PatronId = patronId;
        LoanId = loanId;
    }
}