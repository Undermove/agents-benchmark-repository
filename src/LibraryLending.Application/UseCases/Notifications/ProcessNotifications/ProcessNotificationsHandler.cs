using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessNotifications;

/// <summary>
/// Handler for the complete notification processing workflow.
/// First checks for overdue loans and creates notifications, then sends pending notifications.
/// </summary>
public class ProcessNotificationsHandler : IRequestHandler<ProcessNotificationsCommand, ProcessNotificationsResult>
{
    private readonly IMediator _mediator;

    public ProcessNotificationsHandler(IMediator mediator)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
    }

    public async Task<ProcessNotificationsResult> Handle(ProcessNotificationsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Step 1: Check for overdue loans and create notifications
            var checkResult = await _mediator.Send(new CheckOverdueLoansCommand(), cancellationToken);

            // Step 2: Send pending notifications (including newly created ones)
            var sendResult = await _mediator.Send(new SendNotificationsCommand(), cancellationToken);

            return new ProcessNotificationsResult(checkResult, sendResult);
        }
        catch (Exception)
        {
            throw;
        }
    }
}