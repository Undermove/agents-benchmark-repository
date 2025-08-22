namespace LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;

public record CheckOverdueLoansResult(int OverdueLoansFound, int NotificationsCreated);