using LibraryLending.Application.Services.OverdueNotifications;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.WebApi.Background;

public class NotificationDispatcherService : BackgroundService
{
    private readonly ILogger<NotificationDispatcherService> _logger;
    private readonly IOverdueNotificationService _notificationService;

    public NotificationDispatcherService(
        ILogger<NotificationDispatcherService> logger,
        IOverdueNotificationService notificationService)
    {
        _logger = logger;
        _notificationService = notificationService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NotificationDispatcherService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var sent = await _notificationService.DispatchPendingBatchAsync(100, stoppingToken);
                if (sent > 0)
                {
                    _logger.LogInformation("Dispatched {Count} overdue notifications", sent);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error dispatching overdue notifications");
            }

            // Poll every minute
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                // Ignore when stopping
            }
        }

        _logger.LogInformation("NotificationDispatcherService stopping");
    }
}
