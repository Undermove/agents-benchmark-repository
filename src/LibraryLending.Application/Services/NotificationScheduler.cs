using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibraryLending.Application.Services
{
    public class NotificationScheduler
    {
        private readonly ILendingRepository _lendingRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IMailService _mailService;
        private readonly ILogger<NotificationScheduler> _logger;

        public NotificationScheduler(ILendingRepository lendingRepository, 
            INotificationRepository notificationRepository, 
            IMailService mailService, 
            ILogger<NotificationScheduler> logger)
        {
            _lendingRepository = lendingRepository;
            _notificationRepository = notificationRepository;
            _mailService = mailService;
            _logger = logger;
        }

        public async Task ProcessPendingNotifications()
        {
            var pendingNotifications = await _notificationRepository.GetUndeliveredNotifications();
            if (!pendingNotifications.Any())
            {
                _logger.LogInformation("No pending notifications found.");
                return;
            }

            foreach (var notification in pendingNotifications)
            {
                try
                {
                    await _mailService.SendEmailAsync(notification.BorrowerEmail, 
                        "Overdue Book Notification (Retry)", 
                        "This is a reminder regarding the overdue book.");

                    // Mark as delivered and save
                    notification.IsDelivered = true;
                    _logger.LogInformation($"Retry successful for notification {notification.Id}");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed retry for notification {notification.Id}: {ex.Message}");
                }
            }

            await _notificationRepository.SaveChangesAsync();
        }

        public async Task ProcessOverdueNotifications()
        {
            var overdueLendings = await _lendingRepository.GetOverdueLendings();
            foreach (var lending in overdueLendings)
            {
                var existingNotification = await _notificationRepository.GetNotificationByLendingId(lending.Id);
                if (existingNotification != null && existingNotification.IsDelivered)
                {
                    continue; // Skip if already notified
                }

                try
                {
                    await _mailService.SendEmailAsync(lending.BorrowerEmail, 
                        "Overdue Book Notification", 
                        $"The book \"{lending.BookTitle}\" is overdue. Please return it as soon as possible.");

                    // Record successful notification
                    var notification = new NotificationAttempt
                    {
                        LendingId = lending.Id,
                        BorrowerEmail = lending.BorrowerEmail,
                        IsDelivered = true
                    };
                    _notificationRepository.Add(notification);

                    _logger.LogInformation($"Notification sent to {lending.BorrowerEmail} for lending {lending.Id}");
                }
                catch (Exception ex)
                {
                    // Record the failed attempt
                    var notification = new NotificationAttempt
                    {
                        LendingId = lending.Id,
                        BorrowerEmail = lending.BorrowerEmail,
                        IsDelivered = false
                    };
                    _notificationRepository.Add(notification);

                    _logger.LogError($"Failed to send notification to {lending.BorrowerEmail} for lending {lending.Id}. Exception: {ex.Message}");
                }
            }
            await _notificationRepository.SaveChangesAsync();
        }
    }
}
