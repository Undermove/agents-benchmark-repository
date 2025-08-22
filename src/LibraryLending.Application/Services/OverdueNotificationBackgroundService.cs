using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.Services;

public class OverdueNotificationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueNotificationBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1); // Check every hour

    public OverdueNotificationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<OverdueNotificationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Overdue Notification Background Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;
                
                // Run at 9 AM UTC every day, or if it's the first run and it's past 9 AM
                if (now.Hour == 9 && now.Minute < 5) // 5-minute window
                {
                    await ProcessOverdueNotifications(stoppingToken);
                }
                
                // Also check for retry notifications every hour
                await ProcessRetryNotifications(stoppingToken);
                
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Overdue Notification Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in Overdue Notification Background Service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5 minutes before retrying
            }
        }
    }

    private async Task ProcessOverdueNotifications(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        _logger.LogInformation("Processing overdue notifications");
        
        var command = new ProcessOverdueNotificationsCommand();
        var result = await mediator.Send(command, cancellationToken);
        
        _logger.LogInformation("Overdue notifications processing completed. Processed: {ProcessedCount}, Successful: {SuccessfulCount}, Failed: {FailedCount}",
            result.ProcessedCount, result.SuccessfulCount, result.FailedCount);

        if (result.Errors.Any())
        {
            _logger.LogWarning("Errors occurred during processing: {Errors}", string.Join("; ", result.Errors));
        }
    }

    private async Task ProcessRetryNotifications(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new ProcessOverdueNotificationsCommand();
        var result = await mediator.Send(command, cancellationToken);
        
        if (result.ProcessedCount > 0)
        {
            _logger.LogInformation("Retry notifications processing completed. Processed: {ProcessedCount}, Successful: {SuccessfulCount}, Failed: {FailedCount}",
                result.ProcessedCount, result.SuccessfulCount, result.FailedCount);
        }
    }
}