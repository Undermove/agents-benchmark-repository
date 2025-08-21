using LibraryLending.Application.DTOs;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Reservations.ReserveBook;

public class ReserveBookHandler : IRequestHandler<ReserveBookCommand, BookReservationDto>
{
    private readonly IReservationService _reservationService;
    private readonly IPatronRepository _patronRepository;

    public ReserveBookHandler(
        IReservationService reservationService,
        IPatronRepository patronRepository)
    {
        _reservationService = reservationService;
        _patronRepository = patronRepository;
    }

    public async Task<BookReservationDto> Handle(ReserveBookCommand request, CancellationToken cancellationToken)
    {
        // Проверяем, что читатель существует и активен
        var patron = await _patronRepository.GetByIdAsync(request.PatronId, cancellationToken);
        if (patron == null)
            throw new ArgumentException($"Patron with ID {request.PatronId} not found.");

        if (!patron.Active)
            throw new InvalidOperationException($"Patron {request.PatronId} is not active.");

        // Создаем резервирование
        var reservation = await _reservationService.CreateReservationAsync(
            request.BookId, 
            request.PatronId, 
            cancellationToken);

        return BookReservationDto.FromEntity(reservation);
    }
}