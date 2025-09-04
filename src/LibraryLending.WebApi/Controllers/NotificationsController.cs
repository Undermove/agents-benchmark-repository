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

    /// <summary>
    /// Manually trigger checking for overdue loans and creating notifications
    /// </summary>
    [HttpPost("check-overdue-loans")]
    public async Task<ActionResult<CheckOverdueLoansResult>> CheckOverdueLoans(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CheckOverdueLoansCommand(), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Manually trigger sending pending notifications
    /// </summary>
    [HttpPost("send-notifications")]
    public async Task<ActionResult<SendNotificationsResult>> SendNotifications(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SendNotificationsCommand(), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Run complete notification process: check overdue loans and send notifications
    /// </summary>
    [HttpPost("process-notifications")]
    public async Task<ActionResult<ProcessNotificationsResult>> ProcessNotifications(CancellationToken cancellationToken)
    {
        // First check for overdue loans
        var checkResult = await _mediator.Send(new CheckOverdueLoansCommand(), cancellationToken);
        
        // Then send notifications
        var sendResult = await _mediator.Send(new SendNotificationsCommand(), cancellationToken);

        var result = new ProcessNotificationsResult(
            CheckResult: checkResult,
            SendResult: sendResult);

        return Ok(result);
    }
}

public record ProcessNotificationsResult(
    CheckOverdueLoansResult CheckResult,
    SendNotificationsResult SendResult);