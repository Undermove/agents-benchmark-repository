using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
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
        _mediator = mediator;
    }

    [HttpPost("check-overdue")]
    public async Task<ActionResult<CheckOverdueLoansResult>> CheckOverdueLoans(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CheckOverdueLoansCommand(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("send-notifications")]
    public async Task<ActionResult<SendNotificationsResult>> SendNotifications(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SendNotificationsCommand(), cancellationToken);
        return Ok(result);
    }
}