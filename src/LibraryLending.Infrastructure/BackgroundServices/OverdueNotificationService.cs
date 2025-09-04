using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.BackgroundServices;

public class OverdueNotificationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueNotificationService> _logger;
    private readonly TimeSpan _dailyCheckInterval = TimeSpan.FromHours(24);
    private readonly TimeSpan _sendInterval = TimeSpan.FromMinutes(30);
    
    private DateTime _lastDailyCheck = DateTime.MinValue;

    public OverdueNotificationService(
        IServiceProvider serviceProvider,
        ILogger<OverdueNotificationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OverdueNotificationService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                // Check if daily overdue check is due
                var now = DateTime.UtcNow;
                var timeSinceLastCheck = now - _lastDailyCheck;
                
                if (timeSinceLastCheck >= _dailyCheckInterval)
                {
                    _logger.LogInformation("Running daily overdue loans check");
                    
                    var checkResult = await mediator.Send(new CheckOverdueLoansCommand(), stoppingToken);
                    
                    _logger.LogInformation("Daily check completed: {TotalOverdue} overdue loans, {NewNotifications} new notifications created, {ExistingNotifications} already existed",
                        checkResult.TotalOverdueLoans, checkResult.NewNotificationsCreated, checkResult.ExistingNotifications);
                    
                    _lastDailyCheck = now;
                }

                // Always try to send pending notifications
                _logger.LogDebug("Running notification sending process");
                
                var sendResult = await mediator.Send(new SendNotificationsCommand(), stoppingToken);
                
                if (sendResult.TotalProcessed > 0)
                {
                    _logger.LogInformation("Notification sending completed: {TotalProcessed} processed, {SuccessfulSent} sent, {Failed} failed, {Retries} retries",
                        sendResult.TotalProcessed, sendResult.SuccessfulSent, sendResult.Failed, sendResult.Retries);
                }
                else
                {
                    _logger.LogDebug("No notifications to process");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in OverdueNotificationService");
            }

            // Wait for the send interval before next iteration
            try
            {
                await Task.Delay(_sendInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                break;
            }
        }

        _logger.LogInformation("OverdueNotificationService stopped");
    }
}