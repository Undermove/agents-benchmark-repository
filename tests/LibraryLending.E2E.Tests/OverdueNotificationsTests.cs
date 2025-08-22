using System.Net.Http.Json;
using FluentAssertions;
using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.E2E.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryLending.E2E.Tests;

public class OverdueNotificationsTests : IntegrationTestBase
{
    public OverdueNotificationsTests(LibraryWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithOverdueLoan_ShouldCreateAndSendNotification()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var (book, patron, loan) = await CreateOverdueLoanAsync();

        // Act
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(1);
        result.FailedCount.Should().Be(0);
        result.Errors.Should().BeEmpty();

        // Verify notification was created and marked as sent
        using var context = GetDbContext();
        var notification = await context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == loan.Id);

        notification.Should().NotBeNull();
        notification!.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAt.Should().NotBeNull();
        notification.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithFailingEmailService_ShouldMarkNotificationAsFailed()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var (book, patron, loan) = await CreateOverdueLoanWithFailingEmailAsync();

        // Act
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(1);
        result.Errors.Should().HaveCount(1);

        // Verify notification was created and marked as failed
        using var context = GetDbContext();
        var notification = await context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == loan.Id);

        notification.Should().NotBeNull();
        notification!.Status.Should().Be(NotificationStatus.Failed);
        notification.SentAt.Should().BeNull();
        notification.ErrorMessage.Should().NotBeNull();
        notification.RetryCount.Should().Be(1);
        notification.NextRetryAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithExceptionInEmailService_ShouldMarkNotificationAsFailed()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var (book, patron, loan) = await CreateOverdueLoanWithExceptionEmailAsync();

        // Act
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(1);
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Should().Contain("Exception occurred while sending notification");

        // Verify notification was created and marked as failed
        using var context = GetDbContext();
        var notification = await context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == loan.Id);

        notification.Should().NotBeNull();
        notification!.Status.Should().Be(NotificationStatus.Failed);
        notification.SentAt.Should().BeNull();
        notification.ErrorMessage.Should().Contain("Simulated email service exception");
        notification.RetryCount.Should().Be(1);
        notification.NextRetryAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithExistingNotification_ShouldNotCreateDuplicate()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var (book, patron, loan) = await CreateOverdueLoanAsync();

        // First processing
        await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Act - Second processing
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(0); // No new notifications to process
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(0);

        // Verify only one notification exists
        using var context = GetDbContext();
        var notifications = await context.OverdueNotifications
            .Where(n => n.LoanId == loan.Id)
            .ToListAsync();

        notifications.Should().HaveCount(1);
        notifications[0].Status.Should().Be(NotificationStatus.Sent);
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithFailedNotificationReadyForRetry_ShouldRetryNotification()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var (book, patron, loan) = await CreateOverdueLoanWithFailingEmailAsync();

        // First processing - should fail
        await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Manually update the notification to be ready for retry
        using (var dbContext = GetDbContext())
        {
            var notificationEntity = await dbContext.OverdueNotifications
                .FirstAsync(n => n.LoanId == loan.Id);
            
            // Set NextRetryAt to past time to make it ready for retry
            notificationEntity.SetNextRetryAt(DateTime.UtcNow.AddMinutes(-1));
            
            await dbContext.SaveChangesAsync();
        }

        // Change patron email to success case
        using (var dbContext2 = GetDbContext())
        {
            var patronEntity = await dbContext2.Patrons.FirstAsync(p => p.Id == patron.Id);
            patronEntity.SetEmail(LibraryLending.Domain.ValueObjects.Email.Create("success@example.com"));
            await dbContext2.SaveChangesAsync();
        }

        // Act - Second processing should retry
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(1);
        result.FailedCount.Should().Be(0);

        // Verify notification is now marked as sent
        using var context = GetDbContext();
        var notification = await context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == loan.Id);

        notification.Should().NotBeNull();
        notification!.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAt.Should().NotBeNull();
        notification.RetryCount.Should().Be(1); // Should still show it was retried once
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithMultipleOverdueLoans_ShouldProcessAll()
    {
        // Arrange
        await CleanupDatabaseAsync();
        var loan1 = await CreateOverdueLoanAsync();
        var loan2 = await CreateOverdueLoanWithFailingEmailAsync();

        // Act
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(2);
        result.SuccessfulCount.Should().Be(1);
        result.FailedCount.Should().Be(1);
        result.Errors.Should().HaveCount(1);

        // Verify both notifications were created
        using var context = GetDbContext();
        var notifications = await context.OverdueNotifications.ToListAsync();
        notifications.Should().HaveCount(2);

        var successNotification = notifications.First(n => n.LoanId == loan1.loan.Id);
        successNotification.Status.Should().Be(NotificationStatus.Sent);

        var failedNotification = notifications.First(n => n.LoanId == loan2.loan.Id);
        failedNotification.Status.Should().Be(NotificationStatus.Failed);
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithNoOverdueLoans_ShouldProcessZeroNotifications()
    {
        // Arrange
        await CleanupDatabaseAsync();
        // No overdue loans created

        // Act
        var response = await HttpClient.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.Should().BeSuccessful();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(0);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(0);
        result.Errors.Should().BeEmpty();

        // Verify no notifications were created
        using var context = GetDbContext();
        var notifications = await context.OverdueNotifications.ToListAsync();
        notifications.Should().BeEmpty();
    }
}