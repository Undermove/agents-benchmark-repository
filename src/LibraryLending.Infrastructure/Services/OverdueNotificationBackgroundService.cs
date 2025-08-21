using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Infrastructure.Services;

public class OverdueNotificationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OverdueNotificationBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);

    public OverdueNotificationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<OverdueNotificationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                
                _logger.LogInformation("Starting overdue notifications check at {Time}", DateTime.UtcNow);
                
                await mediator.Send(new ProcessOverdueNotificationsCommand(), stoppingToken);
                
                _logger.LogInformation("Completed overdue notifications check at {Time}", DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing overdue notifications");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }
}