using LibraryLending.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.BackgroundServices;

public class OverdueNotificationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueNotificationBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);
    private readonly TimeSpan _retryInterval = TimeSpan.FromHours(1);

    public OverdueNotificationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OverdueNotificationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Overdue notification background service started");

        var lastDailyCheck = DateTime.MinValue;
        var lastRetryCheck = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;

                if (now - lastDailyCheck >= _checkInterval)
                {
                    await PerformDailyCheckAsync(stoppingToken);
                    lastDailyCheck = now;
                }

                if (now - lastRetryCheck >= _retryInterval)
                {
                    await RetryFailedNotificationsAsync(stoppingToken);
                    lastRetryCheck = now;
                }

                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in overdue notification background service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("Overdue notification background service stopped");
    }

    private async Task PerformDailyCheckAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting daily overdue notifications check");

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationService = scope.ServiceProvider.GetRequiredService<IOverdueNotificationService>();
            
            await notificationService.CheckAndSendOverdueNotificationsAsync(cancellationToken);
            
            _logger.LogInformation("Completed daily overdue notifications check");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during daily overdue notifications check");
            throw;
        }
    }

    private async Task RetryFailedNotificationsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting retry of failed notifications");

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var notificationService = scope.ServiceProvider.GetRequiredService<IOverdueNotificationService>();
            
            await notificationService.RetryFailedNotificationsAsync(cancellationToken);
            
            _logger.LogInformation("Completed retry of failed notifications");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during failed notifications retry");
        }
    }
}