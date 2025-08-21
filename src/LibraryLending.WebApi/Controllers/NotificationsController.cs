using LibraryLending.Application.UseCases.Notifications.ProcessPendingNotifications;
using LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;
using LibraryLending.Application.UseCases.Notifications.SendOverdueNotifications;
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

    [HttpPost("send-overdue")]
    public async Task<ActionResult<SendOverdueNotificationsResult>> SendOverdueNotifications(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(new SendOverdueNotificationsCommand(), cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Internal server error", details = ex.Message });
        }
    }

    [HttpPost("retry-failed")]
    public async Task<ActionResult<RetryFailedNotificationsResult>> RetryFailedNotifications(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(new RetryFailedNotificationsCommand(), cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Internal server error", details = ex.Message });
        }
    }

    [HttpPost("process-pending")]
    public async Task<ActionResult<ProcessPendingNotificationsResult>> ProcessPendingNotifications(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.Send(new ProcessPendingNotificationsCommand(), cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Internal server error", details = ex.Message });
        }
    }
}