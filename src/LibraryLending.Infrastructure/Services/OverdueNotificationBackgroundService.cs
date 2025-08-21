using LibraryLending.Application.UseCases.Notifications.ProcessPendingNotifications;
using LibraryLending.Application.UseCases.Notifications.RetryFailedNotifications;
using LibraryLending.Application.UseCases.Notifications.SendOverdueNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services;

public class OverdueNotificationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueNotificationBackgroundService> _logger;
    private readonly TimeSpan _dailyCheckInterval = TimeSpan.FromHours(24);
    private readonly TimeSpan _retryInterval = TimeSpan.FromHours(1);

    public OverdueNotificationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<OverdueNotificationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Overdue Notification Background Service started");

        await ProcessPendingNotificationsOnStartup(stoppingToken);

        var lastDailyCheck = DateTime.UtcNow.Date;
        var lastRetryCheck = DateTime.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;

                if (now.Date > lastDailyCheck)
                {
                    await PerformDailyCheck(stoppingToken);
                    lastDailyCheck = now.Date;
                }

                if (now - lastRetryCheck >= _retryInterval)
                {
                    await RetryFailedNotifications(stoppingToken);
                    lastRetryCheck = now;
                }

                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Overdue Notification Background Service cancelled");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Overdue Notification Background Service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private async Task ProcessPendingNotificationsOnStartup(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing pending notifications on startup");

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(new ProcessPendingNotificationsCommand(), cancellationToken);
            _logger.LogInformation("Startup: Processed {Total} pending notifications, {Sent} sent, {Failed} failed",
                result.TotalProcessed, result.SuccessfullySent, result.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending notifications on startup");
        }
    }

    private async Task PerformDailyCheck(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Performing daily overdue notifications check");

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(new SendOverdueNotificationsCommand(), cancellationToken);
            _logger.LogInformation("Daily check: Processed {Total} overdue loans, {Sent} notifications sent, {Failed} failed",
                result.TotalProcessed, result.SuccessfullySent, result.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during daily overdue notifications check");
        }
    }

    private async Task RetryFailedNotifications(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Retrying failed notifications");

        try
        {
            using var scope = _serviceProvider.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(new RetryFailedNotificationsCommand(), cancellationToken);
            
            if (result.TotalRetried > 0)
            {
                _logger.LogInformation("Retry: Processed {Total} failed notifications, {Sent} sent, {Failed} still failed",
                    result.TotalRetried, result.SuccessfullySent, result.StillFailed);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrying failed notifications");
        }
    }
}