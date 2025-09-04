using MediatR;

namespace LibraryLending.Application.UseCases.Overdues.ProcessQueue;

public record ProcessNotificationQueueCommand(int MaxBatchSize = 50) : IRequest<int>;
