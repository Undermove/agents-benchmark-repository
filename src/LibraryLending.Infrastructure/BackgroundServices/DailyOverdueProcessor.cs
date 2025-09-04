using LibraryLending.Application.UseCases.Overdues.ProcessQueue;
using LibraryLending.Application.UseCases.Overdues.ScanOverdues;
using MediatR;
using Microsoft.Extensions.Hosting;

namespace LibraryLending.Infrastructure.BackgroundServices;

public class DailyOverdueProcessor : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _delay;

    public DailyOverdueProcessor(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _delay = TimeSpan.FromDays(1);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial delay small to quickly start in dev; can be adjusted via config if needed.
        var initialDelay = TimeSpan.FromSeconds(5);
        try
        {
            await Task.Delay(initialDelay, stoppingToken);
        }
        catch { /* ignore */ }

        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _serviceProvider.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            try
            {
                await mediator.Send(new ScanOverduesCommand(), stoppingToken);
                await mediator.Send(new ProcessNotificationQueueCommand(), stoppingToken);
            }
            catch
            {
                // swallow to keep the service running; errors will be retried next cycle
            }

            try
            {
                await Task.Delay(_delay, stoppingToken);
            }
            catch { /* cancelled */ }
        }
    }
}
