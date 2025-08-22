using System.Text;
using LibraryLending.Application.Services;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;

namespace LibraryLending.Application.Services.OverdueNotifications;

public class OverdueNotificationService : IOverdueNotificationService
{
    private readonly ILoanRepository _loanRepository;
    private readonly IOverdueNotificationRepository _notificationRepository;
    private readonly IEmailSender _emailSender;

    public OverdueNotificationService(
        ILoanRepository loanRepository,
        IOverdueNotificationRepository notificationRepository,
        IEmailSender emailSender)
    {
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
        _emailSender = emailSender;
    }

    public async Task EnqueueOverdueForAllAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var overdueLoans = await _loanRepository.GetOverdueActiveLoansAsync(now, cancellationToken);

        foreach (var loan in overdueLoans)
        {
            if (!await _notificationRepository.ExistsForLoanAsync(loan.Id, cancellationToken))
            {
                var notification = new OverdueNotification(loan.Id, loan.PatronId, now);
                await _notificationRepository.AddAsync(notification, cancellationToken);
            }
        }
    }

    public async Task<int> DispatchPendingBatchAsync(int take = 100, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var pending = await _notificationRepository.GetPendingDueAsync(now, take, cancellationToken);
        var processed = 0;

        foreach (var notification in pending)
        {
            // Load loan for context (email, title, due date)
            var loan = await _loanRepository.GetByIdAsync(notification.LoanId, cancellationToken);
            if (loan == null)
            {
                // Missing loan - mark as sent to avoid endless retries
                notification.MarkSent(now);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                continue;
            }
            if (loan.IsReturned)
            {
                // No longer relevant
                notification.MarkSent(now);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                continue;
            }

            try
            {
                var to = loan.Patron.Email.Value;
                var subject = $"Overdue book: {loan.Book.Title}";
                var body = BuildEmailBody(loan);

                await _emailSender.SendAsync(to, subject, body, cancellationToken);

                notification.MarkSent(DateTime.UtcNow);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                processed++;
            }
            catch
            {
                var backoff = ComputeBackoff(notification.AttemptCount + 1);
                notification.RecordAttempt(DateTime.UtcNow, backoff);
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
            }
        }

        return processed;
    }

    private static string BuildEmailBody(Loan loan)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hello, {loan.Patron.FullName}!");
        sb.AppendLine();
        sb.AppendLine("This is a reminder that you have an overdue book:");
        sb.AppendLine($"- Title: {loan.Book.Title}");
        sb.AppendLine($"- Author: {loan.Book.Author}");
        sb.AppendLine($"- Due date (UTC): {loan.DueAt:yyyy-MM-dd HH:mm}");
        sb.AppendLine();
        sb.AppendLine("Please return the book as soon as possible.");
        return sb.ToString();
    }

    private static TimeSpan ComputeBackoff(int attempt)
    {
        // Exponential backoff: 15m, 30m, 1h, 2h, 4h, 8h, 16h, 24h (cap)
        var minutes = attempt switch
        {
            <= 1 => 15,
            2 => 30,
            3 => 60,
            4 => 120,
            5 => 240,
            6 => 480,
            7 => 960,
            _ => 1440
        };
        return TimeSpan.FromMinutes(minutes);
    }
}
