using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

public class SendNotificationsHandler : IRequestHandler<SendNotificationsCommand, SendNotificationsResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<SendNotificationsHandler> _logger;

    public SendNotificationsHandler(
        INotificationRepository notificationRepository,
        IEmailService emailService,
        ILogger<SendNotificationsHandler> logger)
    {
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<SendNotificationsResult> Handle(SendNotificationsCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting notification sending process");

        // Get pending notifications (first attempt)
        var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
        
        // Get failed notifications ready for retry
        var retryNotifications = await _notificationRepository.GetNotificationsForRetryAsync(cancellationToken);

        // Combine both collections
        var allNotifications = pendingNotifications.Concat(retryNotifications).ToList();
        
        _logger.LogInformation("Found {TotalNotifications} notifications to process: {PendingCount} pending, {RetryCount} for retry",
            allNotifications.Count, pendingNotifications.Count(), retryNotifications.Count());

        var totalProcessed = 0;
        var successfulSent = 0;
        var failed = 0;
        var retries = 0;

        foreach (var notification in allNotifications)
        {
            totalProcessed++;
            var isRetry = notification.AttemptCount > 0;
            
            if (isRetry)
            {
                retries++;
            }

            try
            {
                var success = await _emailService.SendEmailAsync(
                    notification.Email,
                    notification.Subject,
                    notification.Body,
                    cancellationToken);

                if (success)
                {
                    notification.MarkAsSent();
                    successfulSent++;
                    
                    _logger.LogInformation("Successfully sent notification {NotificationId} to {Email} (Attempt {AttemptCount})",
                        notification.Id, notification.Email, notification.AttemptCount + 1);
                }
                else
                {
                    notification.MarkAsFailed("Email service returned failure");
                    failed++;
                    
                    _logger.LogWarning("Failed to send notification {NotificationId} to {Email} (Attempt {AttemptCount}): Email service returned failure",
                        notification.Id, notification.Email, notification.AttemptCount);
                }
            }
            catch (Exception ex)
            {
                var errorMessage = $"Exception occurred: {ex.Message}";
                notification.MarkAsFailed(errorMessage);
                failed++;
                
                _logger.LogError(ex, "Exception while sending notification {NotificationId} to {Email} (Attempt {AttemptCount})",
                    notification.Id, notification.Email, notification.AttemptCount);
            }

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        if (totalProcessed > 0)
        {
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Notification sending completed. Processed: {TotalProcessed}, Sent: {SuccessfulSent}, Failed: {Failed}, Retries: {Retries}",
            totalProcessed, successfulSent, failed, retries);

        return new SendNotificationsResult(
            TotalProcessed: totalProcessed,
            SuccessfulSent: successfulSent,
            Failed: failed,
            Retries: retries);
    }
}