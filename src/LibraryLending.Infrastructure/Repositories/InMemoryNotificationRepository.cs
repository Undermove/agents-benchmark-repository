using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;

namespace LibraryLending.Infrastructure.Repositories
{
    public class InMemoryNotificationRepository : INotificationRepository
    {
        private readonly ConcurrentDictionary<Guid, NotificationAttempt> _data = new();

        public Task<NotificationAttempt> GetNotificationByLendingId(Guid lendingId)
        {
            var notification = _data.Values.SingleOrDefault(n => n.LendingId == lendingId);
            return Task.FromResult(notification);
        }

        public Task<IEnumerable<NotificationAttempt>> GetUndeliveredNotifications()
        {
            var undelivered = _data.Values.Where(n => !n.IsDelivered);
            return Task.FromResult(undelivered.AsEnumerable());
        }

        public void Add(NotificationAttempt notification)
        {
            _data[notification.Id] = notification;
        }

        public Task SaveChangesAsync()
        {
            // Simulate save operation
            return Task.CompletedTask;
        }
    }
}
