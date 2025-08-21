using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.Services;

public class HoldExpirationService : IHoldExpirationService
{
    private readonly IHoldRepository _holdRepository;
    private readonly IReservationService _reservationService;
    private readonly IMediator _mediator;
    private readonly ILogger<HoldExpirationService> _logger;

    public HoldExpirationService(
        IHoldRepository holdRepository,
        IReservationService reservationService,
        IMediator mediator,
        ILogger<HoldExpirationService> logger)
    {
        _holdRepository = holdRepository;
        _reservationService = reservationService;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task ProcessExpiredHoldsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var expiredHolds = await _holdRepository.GetExpiredHoldsAsync(cancellationToken);
            
            foreach (var hold in expiredHolds)
            {
                _logger.LogInformation("Processing expired hold {HoldId} for patron {PatronId}", 
                    hold.Id, hold.PatronId);

                try
                {
                    var nextHold = await _reservationService.ProcessExpiredHoldAsync(hold.Id, cancellationToken);
                    
                    // Публикуем события
                    var events = await _reservationService.GetPendingEventsAsync(cancellationToken);
                    foreach (var domainEvent in events)
                    {
                        await _mediator.Publish(domainEvent, cancellationToken);
                    }
                    await _reservationService.ClearPendingEventsAsync(cancellationToken);

                    if (nextHold != null)
                    {
                        _logger.LogInformation("Created new hold {NewHoldId} for patron {PatronId}", 
                            nextHold.Id, nextHold.PatronId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing expired hold {HoldId}", hold.Id);
                    // Продолжаем обработку других hold, не прерывая процесс
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expired holds");
            throw;
        }
    }
}