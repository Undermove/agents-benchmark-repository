using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using MediatR;

namespace LibraryLending.Application.UseCases.Notifications.SendNotifications;

public class SendNotificationsHandler : IRequestHandler<SendNotificationsCommand, SendNotificationsResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;

    public SendNotificationsHandler(
        INotificationRepository notificationRepository,
        IEmailService emailService)
    {
        _notificationRepository = notificationRepository;
        _emailService = emailService;
    }

    public async Task<SendNotificationsResult> Handle(SendNotificationsCommand request, CancellationToken cancellationToken)
    {
        var pendingNotifications = await _notificationRepository.GetPendingNotificationsAsync(cancellationToken);
        var retryNotifications = await _notificationRepository.GetNotificationsForRetryAsync(cancellationToken);
        
        var allNotifications = pendingNotifications.Concat(retryNotifications).ToList();
        
        var sent = 0;
        var failed = 0;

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
                    sent++;
                }
                else
                {
                    notification.MarkAsFailed("Email service returned false");
                    failed++;
                }

                await _notificationRepository.UpdateAsync(notification, cancellationToken);
            }
            catch (Exception ex)
            {
                notification.MarkAsFailed(ex.Message);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                failed++;
            }
        }

        if (allNotifications.Any())
        {
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return new SendNotificationsResult(sent, failed, allNotifications.Count);
    }
}