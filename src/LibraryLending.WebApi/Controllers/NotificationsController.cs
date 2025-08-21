using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;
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

    [HttpPost("process-overdue")]
    public async Task<IActionResult> ProcessOverdueNotifications(CancellationToken cancellationToken)
    {
        await _mediator.Send(new ProcessOverdueNotificationsCommand(), cancellationToken);
        return Ok(new { Message = "Overdue notifications processed successfully." });
    }

    [HttpPost("retry-failed")]
    public async Task<IActionResult> RetryFailedNotifications(CancellationToken cancellationToken)
    {
        await _mediator.Send(new RetryFailedNotificationsCommand(), cancellationToken);
        return Ok(new { Message = "Failed notifications retry completed." });
    }
}