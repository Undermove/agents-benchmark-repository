namespace LibraryLending.Domain.Exceptions;

public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
    protected DomainException(string message, Exception innerException) : base(message, innerException) { }
}

public class BookUnavailableException : DomainException
{
    public BookUnavailableException(Guid bookId) 
        : base($"Book with ID {bookId} is not available for loan.") { }
}

public class LoanAlreadyReturnedException : DomainException
{
    public LoanAlreadyReturnedException(Guid loanId) 
        : base($"Loan with ID {loanId} has already been returned.") { }
}

public class PatronEmailAlreadyExistsException : DomainException
{
    public PatronEmailAlreadyExistsException(string email) 
        : base($"A patron with email {email} already exists.") { }
}

public class BookAlreadyAvailableException : DomainException
{
    public BookAlreadyAvailableException(Guid bookId) 
        : base($"Book with ID {bookId} is already available and does not need reservation.") { }
}

public class PatronAlreadyHasReservationException : DomainException
{
    public PatronAlreadyHasReservationException(Guid patronId, Guid bookId) 
        : base($"Patron {patronId} already has an active reservation for book {bookId}.") { }
}

public class HoldNotActiveException : DomainException
{
    public HoldNotActiveException(Guid holdId) 
        : base($"Hold with ID {holdId} is not active.") { }
}

public class HoldExpiredException : DomainException
{
    public HoldExpiredException(Guid holdId) 
        : base($"Hold with ID {holdId} has expired.") { }
}

public class NoActiveHoldException : DomainException
{
    public NoActiveHoldException(Guid patronId, Guid bookId) 
        : base($"Patron {patronId} does not have an active hold for book {bookId}.") { }
}