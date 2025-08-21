using LibraryLending.Application.DTOs;
using MediatR;

namespace LibraryLending.Application.UseCases.Reservations.ReserveBook;

public record ReserveBookCommand(
    Guid BookId,
    Guid PatronId) : IRequest<BookReservationDto>;