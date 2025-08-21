using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.Services;

public class HoldExpirationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<HoldExpirationBackgroundService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(5); // Проверяем каждые 5 минут

    public HoldExpirationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<HoldExpirationBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Hold expiration background service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var holdExpirationService = scope.ServiceProvider.GetRequiredService<IHoldExpirationService>();
                
                await holdExpirationService.ProcessExpiredHoldsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in hold expiration background service");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("Hold expiration background service stopped");
    }
}