using LibraryLending.Domain.Entities;

namespace LibraryLending.Application.DTOs;

public record HoldDto(
    Guid Id,
    Guid BookId,
    Guid PatronId,
    Guid? ReservationId,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string Status,
    DateTime? ClaimedAt,
    DateTime? ExpiredAt,
    bool IsActive,
    bool IsExpired,
    BookDto? Book = null,
    PatronDto? Patron = null)
{
    public static HoldDto FromEntity(Hold hold)
    {
        return new HoldDto(
            hold.Id,
            hold.BookId,
            hold.PatronId,
            hold.ReservationId,
            hold.CreatedAt,
            hold.ExpiresAt,
            hold.Status.ToString(),
            hold.ClaimedAt,
            hold.ExpiredAt,
            hold.IsActive,
            hold.IsExpired,
            hold.Book != null ? BookDto.FromEntity(hold.Book) : null,
            hold.Patron != null ? PatronDto.FromEntity(hold.Patron) : null
        );
    }
}