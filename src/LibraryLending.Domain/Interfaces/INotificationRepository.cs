using LibraryLending.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LibraryLending.Domain.Interfaces
{
    public interface INotificationRepository
    {
        Task<NotificationAttempt> GetNotificationByLendingId(Guid lendingId);
        void Add(NotificationAttempt notification);
        Task SaveChangesAsync();
    }
}
