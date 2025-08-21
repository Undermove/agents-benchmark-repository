using LibraryLending.Application.DTOs;
using LibraryLending.Application.UseCases.Reservations.ReserveBook;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryLending.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ReservationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Создать резервирование книги
    /// </summary>
    /// <param name="request">Данные для резервирования</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Информация о созданном резервировании</returns>
    [HttpPost]
    public async Task<ActionResult<BookReservationDto>> ReserveBook(
        [FromBody] ReserveBookRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ReserveBookCommand(request.BookId, request.PatronId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}

public record ReserveBookRequest(Guid BookId, Guid PatronId);