using LibraryLending.Application.Services;

namespace LibraryLending.Infrastructure.Services;

public class EmailNotificationService : INotificationService
{
    public async Task<bool> SendOverdueNotificationAsync(string email, string patronName, string bookTitle, DateTime dueDate, CancellationToken cancellationToken = default)
    {
        try
        {
            var subject = "Overdue Book Notification";
            var body = $"Dear {patronName},\n\n" +
                      $"This is a notification that your borrowed book '{bookTitle}' " +
                      $"was due on {dueDate:yyyy-MM-dd} and is now overdue.\n\n" +
                      $"Please return the book as soon as possible.\n\n" +
                      $"Thank you,\nLibrary Management System";

            await SimulateEmailSending(email, subject, body, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task SimulateEmailSending(string email, string subject, string body, CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken);
        
        if (Random.Shared.NextDouble() < 0.1)
        {
            throw new Exception("Email service unavailable");
        }
    }
}