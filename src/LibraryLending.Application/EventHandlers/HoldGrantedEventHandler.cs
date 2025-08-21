using LibraryLending.Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.EventHandlers;

public class HoldGrantedEventHandler : INotificationHandler<HoldGrantedDomainEvent>
{
    private readonly ILogger<HoldGrantedEventHandler> _logger;

    public HoldGrantedEventHandler(ILogger<HoldGrantedEventHandler> logger)
    {
        _logger = logger;
    }

    public async Task Handle(HoldGrantedDomainEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Hold {HoldId} granted to patron {PatronId} for book {BookId} from reservation {ReservationId}",
            notification.HoldId,
            notification.PatronId,
            notification.BookId,
            notification.ReservationId);

        // Здесь можно добавить отправку уведомлений читателю
        // например, email или push-уведомление о том, что книга готова к получению
        
        await Task.CompletedTask;
    }
}