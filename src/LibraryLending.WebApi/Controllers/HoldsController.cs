using LibraryLending.Application.DTOs;
using LibraryLending.Application.UseCases.Holds.ClaimHold;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryLending.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HoldsController : ControllerBase
{
    private readonly IMediator _mediator;

    public HoldsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Получить книгу по hold (превратить hold в выдачу)
    /// </summary>
    /// <param name="request">Данные для получения книги</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Информация о созданной выдаче</returns>
    [HttpPost("claim")]
    public async Task<ActionResult<LoanDto>> ClaimHold(
        [FromBody] ClaimHoldRequest request,
        CancellationToken cancellationToken)
    {
        var command = new ClaimHoldCommand(request.BookId, request.PatronId);
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}

public record ClaimHoldRequest(Guid BookId, Guid PatronId);