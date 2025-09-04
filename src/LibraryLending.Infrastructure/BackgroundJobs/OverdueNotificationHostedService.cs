using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using LibraryLending.Application.Services;

namespace LibraryLending.Infrastructure.BackgroundJobs
{
    public class OverdueNotificationHostedService : IHostedService, IDisposable
    {
        private Timer _timer;
        private readonly NotificationScheduler _scheduler;
        private readonly ILogger<OverdueNotificationHostedService> _logger;

        public OverdueNotificationHostedService(NotificationScheduler scheduler, ILogger<OverdueNotificationHostedService> logger)
        {
            _scheduler = scheduler;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting OverdueNotificationHostedService.");

            // Process pending notifications on startup
            _logger.LogInformation("Processing pending notifications on service startup.");
            await _scheduler.ProcessPendingNotifications();

            _timer = new Timer(DoWork, null, TimeSpan.Zero, TimeSpan.FromDays(1));
        }

        private async void DoWork(object state)
        {
            _logger.LogInformation("Processing overdue notifications.");
            await _scheduler.ProcessOverdueNotifications();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping OverdueNotificationHostedService.");
            _timer?.Change(Timeout.Infinite, 0);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }
}
