using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.ProcessNotifications;

/// <summary>
/// Command to process notifications - both checking for overdue loans and sending pending notifications.
/// This is the main command used by the background service and API endpoints.
/// </summary>
public record ProcessNotificationsCommand() : IRequest<ProcessNotificationsResult>;

/// <summary>
/// Result of the complete notification processing operation.
/// </summary>
public record ProcessNotificationsResult(
    CheckOverdueLoansResult CheckResult,
    SendNotificationsResult SendResult);