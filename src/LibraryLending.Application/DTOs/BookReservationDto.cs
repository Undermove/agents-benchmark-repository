using LibraryLending.Domain.Entities;

namespace LibraryLending.Application.DTOs;

public record BookReservationDto(
    Guid Id,
    Guid BookId,
    Guid PatronId,
    DateTime ReservedAt,
    int QueuePosition,
    string Status,
    DateTime? CancelledAt,
    DateTime? FulfilledAt,
    BookDto? Book = null,
    PatronDto? Patron = null)
{
    public static BookReservationDto FromEntity(BookReservation reservation)
    {
        return new BookReservationDto(
            reservation.Id,
            reservation.BookId,
            reservation.PatronId,
            reservation.ReservedAt,
            reservation.QueuePosition,
            reservation.Status.ToString(),
            reservation.CancelledAt,
            reservation.FulfilledAt,
            reservation.Book != null ? BookDto.FromEntity(reservation.Book) : null,
            reservation.Patron != null ? PatronDto.FromEntity(reservation.Patron) : null
        );
    }
}