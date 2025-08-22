using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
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

    /// <summary>
    /// Manually trigger overdue notifications processing (for testing purposes)
    /// </summary>
    [HttpPost("process-overdue")]
    public async Task<ActionResult<ProcessOverdueNotificationsResult>> ProcessOverdueNotifications(CancellationToken cancellationToken)
    {
        var command = new ProcessOverdueNotificationsCommand();
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(result);
    }
}