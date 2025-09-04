namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

public record CheckOverdueLoansResult(
    int TotalOverdueLoans,
    int NewNotificationsCreated,
    int ExistingNotifications);