using LibraryLending.Application.UseCases.Notifications.CheckOverdue;
using LibraryLending.Application.UseCases.Notifications.RetryFailed;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryLending.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NotificationsController(IMediator mediator)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    [HttpPost("check-overdue")]
    public async Task<ActionResult<CheckOverdueResult>> CheckOverdue(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CheckOverdueCommand(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("retry-failed")]
    public async Task<ActionResult<RetryFailedResult>> RetryFailed(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new RetryFailedNotificationsCommand(), cancellationToken);
        return Ok(result);
    }
}