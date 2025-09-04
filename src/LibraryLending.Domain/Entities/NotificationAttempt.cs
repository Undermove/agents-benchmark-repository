using System;

namespace LibraryLending.Domain.Entities
{
    public class NotificationAttempt
    {
        public Guid Id { get; set; } // Unique Notification Id
        public Guid LendingId { get; set; } // Related Lending Id
        public string BorrowerEmail { get; set; } // Email of the borrower
        public DateTime AttemptedAt { get; set; } // When the notification was attempted
        public bool IsDelivered { get; set; } // True if the notification was successfully delivered

        // Default Constructor
        public NotificationAttempt() 
        {
            AttemptedAt = DateTime.UtcNow;
        }
    }
}
