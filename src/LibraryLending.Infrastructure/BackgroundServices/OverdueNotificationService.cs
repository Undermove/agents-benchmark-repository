using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.BackgroundServices;

public class OverdueNotificationService : BackgroundService
{
    private readonly ILogger<OverdueNotificationService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24); // Daily check
    private readonly TimeSpan _retryInterval = TimeSpan.FromMinutes(30); // Retry every 30 minutes

    public OverdueNotificationService(
        ILogger<OverdueNotificationService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OverdueNotificationService started");

        var lastDailyCheck = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                var now = DateTime.UtcNow;
                
                // Daily check for new overdue loans
                if (now - lastDailyCheck >= _checkInterval)
                {
                    _logger.LogInformation("Starting daily overdue loans check");
                    
                    var checkResult = await mediator.Send(new CheckOverdueLoansCommand(), stoppingToken);
                    
                    _logger.LogInformation(
                        "Daily check completed. Found {OverdueLoans} overdue loans, created {NewNotifications} notifications",
                        checkResult.OverdueLoansFound,
                        checkResult.NotificationsCreated);
                    
                    lastDailyCheck = now;
                }

                // Send pending notifications (including retries)
                _logger.LogDebug("Sending pending notifications");
                
                var sendResult = await mediator.Send(new SendNotificationsCommand(), stoppingToken);
                
                if (sendResult.Total > 0)
                {
                    _logger.LogInformation(
                        "Notification sending completed. Sent: {Sent}, Failed: {Failed}, Total: {Total}",
                        sendResult.Sent,
                        sendResult.Failed,
                        sendResult.Total);
                }

                // Wait before next iteration
                await Task.Delay(_retryInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("OverdueNotificationService is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in OverdueNotificationService");
                
                // Wait a bit before retrying to avoid rapid error loops
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("OverdueNotificationService stopped");
    }
}