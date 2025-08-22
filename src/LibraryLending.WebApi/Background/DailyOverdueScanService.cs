using LibraryLending.Application.Services.OverdueNotifications;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.WebApi.Background;

public class DailyOverdueScanService : BackgroundService
{
    private readonly ILogger<DailyOverdueScanService> _logger;
    private readonly IOverdueNotificationService _notificationService;

    public DailyOverdueScanService(
        ILogger<DailyOverdueScanService> logger,
        IOverdueNotificationService notificationService)
    {
        _logger = logger;
        _notificationService = notificationService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DailyOverdueScanService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Running daily overdue scan...");
                await _notificationService.EnqueueOverdueForAllAsync(stoppingToken);
                _logger.LogInformation("Daily overdue scan completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during daily overdue scan");
            }

            // Wait 24 hours
            try
            {
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (TaskCanceledException)
            {
                // Ignore when stopping
            }
        }

        _logger.LogInformation("DailyOverdueScanService stopping");
    }
}
