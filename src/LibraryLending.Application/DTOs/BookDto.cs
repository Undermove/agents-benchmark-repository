using LibraryLending.Domain.Entities;

namespace LibraryLending.Application.DTOs;

public record BookDto(
    Guid Id,
    string Isbn,
    string Title,
    string Author,
    int TotalCopies,
    int AvailableCopies,
    bool IsAvailable)
{
    public static BookDto FromEntity(Book book)
    {
        return new BookDto(
            book.Id,
            book.Isbn.Value,
            book.Title,
            book.Author,
            book.TotalCopies,
            book.AvailableCopies,
            book.IsAvailable);
    }
}

public record BookListDto(
    IEnumerable<BookDto> Books,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);