using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdue;

public record CheckOverdueCommand : IRequest<CheckOverdueResult>;

public class CheckOverdueResult
{
    public int ProcessedLoans { get; set; }
    public int NotificationsSent { get; set; }
    public int NotificationsFailed { get; set; }
}