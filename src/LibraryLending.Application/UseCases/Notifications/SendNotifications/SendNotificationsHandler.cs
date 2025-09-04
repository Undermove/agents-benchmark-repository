using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

/// <summary>
/// Handler for sending pending notifications via email.
/// </summary>
public class SendNotificationsHandler : IRequestHandler<SendNotificationsCommand, SendNotificationsResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;

    public SendNotificationsHandler(
        INotificationRepository notificationRepository,
        IEmailService emailService)
    {
        _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
    }

    public async Task<SendNotificationsResult> Handle(SendNotificationsCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Get pending notifications
            var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
            
            // Get notifications ready for retry
            var retryNotifications = await _notificationRepository.GetNotificationsForRetryAsync(cancellationToken);
            
            // Combine both collections
            var allNotifications = pendingNotifications.Concat(retryNotifications).ToList();

            int notificationsSent = 0;
            int notificationsFailed = 0;

            foreach (var notification in allNotifications)
            {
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
                        notificationsSent++;
                    }
                    else
                    {
                        notification.MarkAsFailed("Email service returned failure");
                        notificationsFailed++;
                    }

                    _notificationRepository.Update(notification);
                }
                catch (Exception ex)
                {
                    notification.MarkAsFailed($"Exception occurred: {ex.Message}");
                    notificationsFailed++;
                    
                    _notificationRepository.Update(notification);
                }
            }

            // Save all changes
            if (allNotifications.Any())
            {
                await _notificationRepository.SaveChangesAsync(cancellationToken);
            }

            return new SendNotificationsResult(notificationsSent, notificationsFailed);
        }
        catch (Exception)
        {
            throw;
        }
    }
}