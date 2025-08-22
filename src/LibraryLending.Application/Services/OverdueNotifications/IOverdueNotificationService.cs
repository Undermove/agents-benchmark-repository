using System.Threading;
using System.Threading.Tasks;

namespace LibraryLending.Application.Services.OverdueNotifications;

public interface IOverdueNotificationService
{
    Task EnqueueOverdueForAllAsync(CancellationToken cancellationToken = default);
    Task<int> DispatchPendingBatchAsync(int take = 100, CancellationToken cancellationToken = default);
}
