using LibraryLending.Application.UseCases.Notifications.ProcessNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.WebApi.BackgroundServices;

/// <summary>
/// Background service that automatically processes overdue loan notifications.
/// Runs on a configurable schedule to check for overdue loans and send notifications.
/// </summary>
public class OverdueNotificationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueNotificationService> _logger;
    private readonly OverdueNotificationServiceConfiguration _configuration;

    public OverdueNotificationService(
        IServiceProvider serviceProvider,
        ILogger<OverdueNotificationService> logger,
        OverdueNotificationServiceConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OverdueNotificationService starting with interval: {Interval}", _configuration.CheckInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Starting overdue notification check cycle");

                using var scope = _serviceProvider.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

                var result = await mediator.Send(new ProcessNotificationsCommand(), stoppingToken);

                _logger.LogInformation(
                    "Overdue notification cycle completed. " +
                    "Overdue loans processed: {OverdueLoansProcessed}, " +
                    "Notifications created: {NotificationsCreated}, " +
                    "Notifications sent: {NotificationsSent}, " +
                    "Notifications failed: {NotificationsFailed}",
                    result.CheckResult.OverdueLoansProcessed,
                    result.CheckResult.NotificationsCreated,
                    result.SendResult.NotificationsSent,
                    result.SendResult.NotificationsFailed);

                // Wait for the next cycle
                await Task.Delay(_configuration.CheckInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                _logger.LogInformation("OverdueNotificationService cancellation requested");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during overdue notification processing");

                // Wait before retrying to avoid rapid failure loops
                try
                {
                    await Task.Delay(_configuration.ErrorRetryDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        _logger.LogInformation("OverdueNotificationService stopped");
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("OverdueNotificationService is stopping");
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Configuration for the overdue notification background service.
/// </summary>
public class OverdueNotificationServiceConfiguration
{
    /// <summary>
    /// Interval between notification processing cycles.
    /// Default is 30 minutes as specified in the requirements.
    /// </summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Delay before retrying after an error occurs.
    /// </summary>
    public TimeSpan ErrorRetryDelay { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Whether the background service is enabled.
    /// Can be used to disable automatic processing in development or testing.
    /// </summary>
    public bool Enabled { get; set; } = true;
}