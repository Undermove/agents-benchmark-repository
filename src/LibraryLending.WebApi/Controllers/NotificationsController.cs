using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.ProcessNotifications;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryLending.WebApi.Controllers;

/// <summary>
/// Controller for managing overdue loan notifications.
/// Provides endpoints for checking overdue loans, sending notifications, and processing complete workflow.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(IMediator mediator, ILogger<NotificationsController> logger)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Check for overdue loans and create notifications for them.
    /// This endpoint is idempotent - running it multiple times won't create duplicate notifications.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result of the overdue check operation</returns>
    [HttpPost("check-overdue-loans")]
    [ProducesResponseType(typeof(CheckOverdueLoansResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CheckOverdueLoansResult>> CheckOverdueLoans(CancellationToken cancellationToken)
    {
        _logger.LogInformation("API request: Check overdue loans");

        try
        {
            var result = await _mediator.Send(new CheckOverdueLoansCommand(), cancellationToken);
            
            _logger.LogInformation("Check overdue loans completed: {Result}", result);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking overdue loans");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while checking overdue loans");
        }
    }

    /// <summary>
    /// Send pending notifications via email.
    /// This includes both new notifications and retry attempts for previously failed notifications.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result of the notification sending operation</returns>
    [HttpPost("send-notifications")]
    [ProducesResponseType(typeof(SendNotificationsResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<SendNotificationsResult>> SendNotifications(CancellationToken cancellationToken)
    {
        _logger.LogInformation("API request: Send notifications");

        try
        {
            var result = await _mediator.Send(new SendNotificationsCommand(), cancellationToken);
            
            _logger.LogInformation("Send notifications completed: {Result}", result);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while sending notifications");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while sending notifications");
        }
    }

    /// <summary>
    /// Process the complete notification workflow.
    /// This endpoint combines both checking for overdue loans and sending notifications in one operation.
    /// This is the main endpoint used by the background service and for manual processing.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Result of the complete notification processing operation</returns>
    [HttpPost("process-notifications")]
    [ProducesResponseType(typeof(ProcessNotificationsResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ProcessNotificationsResult>> ProcessNotifications(CancellationToken cancellationToken)
    {
        _logger.LogInformation("API request: Process notifications");

        try
        {
            var result = await _mediator.Send(new ProcessNotificationsCommand(), cancellationToken);
            
            _logger.LogInformation("Process notifications completed: {Result}", result);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing notifications");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                "An error occurred while processing notifications");
        }
    }
}