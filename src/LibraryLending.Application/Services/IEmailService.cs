namespace LibraryLending.Application.Services;

public interface IEmailService
{
    Task<EmailResult> SendOverdueNotificationAsync(string recipientEmail, string recipientName, string bookTitle, DateTime dueDate, CancellationToken cancellationToken = default);
}

public class EmailResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }

    public static EmailResult Successful() => new() { Success = true };
    public static EmailResult Failed(string errorMessage) => new() { Success = false, ErrorMessage = errorMessage };
}