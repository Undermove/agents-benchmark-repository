using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

/// <summary>
/// Command to check for overdue loans and create notifications for them.
/// </summary>
public record CheckOverdueLoansCommand() : IRequest<CheckOverdueLoansResult>;

/// <summary>
/// Result of checking overdue loans operation.
/// </summary>
public record CheckOverdueLoansResult(
    int OverdueLoansProcessed,
    int NotificationsCreated);