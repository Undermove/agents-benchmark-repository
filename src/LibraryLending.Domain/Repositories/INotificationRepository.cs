using LibraryLending.Domain.Entities;

namespace LibraryLending.Domain.Repositories;

/// <summary>
/// Repository interface for managing notification entities.
/// </summary>
public interface INotificationRepository
{
    /// <summary>
    /// Gets a notification by its unique identifier.
    /// </summary>
    /// <param name="id">The notification identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The notification if found, null otherwise</returns>
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all pending notifications (not yet sent).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of pending notifications</returns>
    Task<IEnumerable<Notification>> GetPendingNotificationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets notifications that are ready for retry (failed with retry time passed).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Collection of retryable notifications</returns>
    Task<IEnumerable<Notification>> GetNotificationsForRetryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a notification already exists for a specific loan.
    /// </summary>
    /// <param name="loanId">The loan identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if notification exists, false otherwise</returns>
    Task<bool> ExistsForLoanAsync(Guid loanId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a notification by loan identifier.
    /// </summary>
    /// <param name="loanId">The loan identifier</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The notification if found, null otherwise</returns>
    Task<Notification?> GetByLoanIdAsync(Guid loanId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new notification to the repository.
    /// </summary>
    /// <param name="notification">The notification to add</param>
    void Add(Notification notification);

    /// <summary>
    /// Updates an existing notification.
    /// </summary>
    /// <param name="notification">The notification to update</param>
    void Update(Notification notification);

    /// <summary>
    /// Saves all changes to the underlying data store.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Number of entities saved</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}