using LibraryLending.Domain.Events;
using LibraryLending.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.EventHandlers;

public class HoldExpiredEventHandler : INotificationHandler<HoldExpiredDomainEvent>
{
    private readonly ILogger<HoldExpiredEventHandler> _logger;
    private readonly IReservationService _reservationService;
    private readonly IMediator _mediator;

    public HoldExpiredEventHandler(
        ILogger<HoldExpiredEventHandler> logger,
        IReservationService reservationService,
        IMediator mediator)
    {
        _logger = logger;
        _reservationService = reservationService;
        _mediator = mediator;
    }

    public async Task Handle(HoldExpiredDomainEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Hold {HoldId} expired for patron {PatronId} and book {BookId}",
            notification.HoldId,
            notification.PatronId,
            notification.BookId);

        // Пытаемся передать право следующему в очереди
        var nextHold = await _reservationService.ProcessBookReturnAsync(notification.BookId, cancellationToken);
        
        if (nextHold != null)
        {
            // Публикуем события для следующего hold
            var events = await _reservationService.GetPendingEventsAsync(cancellationToken);
            foreach (var domainEvent in events)
            {
                await _mediator.Publish(domainEvent, cancellationToken);
            }
            await _reservationService.ClearPendingEventsAsync(cancellationToken);
        }
    }
}