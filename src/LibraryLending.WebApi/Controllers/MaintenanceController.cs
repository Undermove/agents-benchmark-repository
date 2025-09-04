using LibraryLending.Application.UseCases.Overdues.ProcessQueue;
using LibraryLending.Application.UseCases.Overdues.ScanOverdues;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace LibraryLending.WebApi.Controllers;

[ApiController]
[Route("api/maintenance")]
public class MaintenanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public MaintenanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("overdues/scan")]
    public async Task<ActionResult<int>> ScanOverdues()
    {
        var created = await _mediator.Send(new ScanOverduesCommand());
        return Ok(created);
    }

    [HttpPost("overdues/process-queue")]
    public async Task<ActionResult<int>> ProcessQueue()
    {
        var processed = await _mediator.Send(new ProcessNotificationQueueCommand());
        return Ok(processed);
    }
}
