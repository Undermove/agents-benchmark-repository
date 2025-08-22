using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Services;

public interface INotificationService
{
    Task<bool> SendOverdueNotificationAsync(Loan loan, Patron patron, CancellationToken cancellationToken = default);
}

public class NotificationResult
{
    public bool IsSuccess { get; }
    public string? ErrorMessage { get; }

    private NotificationResult(bool isSuccess, string? errorMessage = null)
    {
        IsSuccess = isSuccess;
        ErrorMessage = errorMessage;
    }

    public static NotificationResult Success() => new(true);
    public static NotificationResult Failure(string errorMessage) => new(false, errorMessage);
}