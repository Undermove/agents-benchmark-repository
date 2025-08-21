namespace LibraryLending.Application.Services;

public interface INotificationService
{
    Task<bool> SendOverdueNotificationAsync(string email, string patronName, string bookTitle, DateTime dueDate, CancellationToken cancellationToken = default);
}