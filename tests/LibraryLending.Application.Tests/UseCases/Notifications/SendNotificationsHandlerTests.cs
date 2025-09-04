using FluentAssertions;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using LibraryLending.Domain.ValueObjects;
using Moq;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class SendNotificationsHandlerTests
{
    private readonly Mock<INotificationRepository> _notificationRepositoryMock;
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly SendNotificationsHandler _handler;

    public SendNotificationsHandlerTests()
    {
        _notificationRepositoryMock = new Mock<INotificationRepository>();
        _emailServiceMock = new Mock<IEmailService>();
        _handler = new SendNotificationsHandler(_notificationRepositoryMock.Object, _emailServiceMock.Object);
    }

    [Fact]
    public async Task Handle_WithNoNotifications_ShouldReturnZeroResults()
    {
        // Arrange
        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(0);
        result.NotificationsFailed.Should().Be(0);
        _emailServiceMock.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithPendingNotifications_ShouldSendSuccessfully()
    {
        // Arrange
        var notification = CreateTestNotification();
        var pendingNotifications = new List<Notification> { notification };

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _emailServiceMock.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(1);
        result.NotificationsFailed.Should().Be(0);
        _emailServiceMock.Verify(x => x.SendEmailAsync(notification.Email, notification.Subject, notification.Body, It.IsAny<CancellationToken>()), Times.Once);
        _notificationRepositoryMock.Verify(x => x.Update(It.Is<Notification>(n => n.Status == NotificationStatus.Sent)), Times.Once);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithEmailServiceFailure_ShouldMarkAsFailed()
    {
        // Arrange
        var notification = CreateTestNotification();
        var pendingNotifications = new List<Notification> { notification };

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _emailServiceMock.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(0);
        result.NotificationsFailed.Should().Be(1);
        _notificationRepositoryMock.Verify(x => x.Update(It.Is<Notification>(n => 
            n.Status == NotificationStatus.Failed && 
            n.AttemptCount == 1)), Times.Once);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithEmailServiceException_ShouldMarkAsFailedWithError()
    {
        // Arrange
        var notification = CreateTestNotification();
        var pendingNotifications = new List<Notification> { notification };
        var expectedException = new InvalidOperationException("Email service error");

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _emailServiceMock.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(0);
        result.NotificationsFailed.Should().Be(1);
        _notificationRepositoryMock.Verify(x => x.Update(It.Is<Notification>(n => 
            n.Status == NotificationStatus.Failed && 
            n.AttemptCount == 1 &&
            n.LastError!.Contains("Email service error"))), Times.Once);
    }

    [Fact]
    public async Task Handle_WithRetryNotifications_ShouldProcessThem()
    {
        // Arrange
        var retryNotification = CreateFailedNotificationForRetry();
        var retryNotifications = new List<Notification> { retryNotification };

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(retryNotifications);
        _emailServiceMock.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(1);
        result.NotificationsFailed.Should().Be(0);
        _notificationRepositoryMock.Verify(x => x.Update(It.Is<Notification>(n => n.Status == NotificationStatus.Sent)), Times.Once);
    }

    [Fact]
    public async Task Handle_WithMixedNotifications_ShouldProcessAll()
    {
        // Arrange
        var pendingNotification = CreateTestNotification();
        var retryNotification = CreateFailedNotificationForRetry();
        
        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { pendingNotification });
        _notificationRepositoryMock.Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { retryNotification });
        _emailServiceMock.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        result.NotificationsSent.Should().Be(2);
        result.NotificationsFailed.Should().Be(0);
        _notificationRepositoryMock.Verify(x => x.Update(It.IsAny<Notification>()), Times.Exactly(2));
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Notification CreateTestNotification()
    {
        var loanId = Guid.NewGuid();
        var email = $"test{Guid.NewGuid():N}@example.com";
        return new Notification(loanId, email, "Test Subject", "Test Body");
    }

    private static Notification CreateFailedNotificationForRetry()
    {
        var notification = CreateTestNotification();
        notification.MarkAsFailed("Previous failure");
        // Simulate that retry time has passed
        typeof(Notification)
            .GetProperty("NextRetryAt")!
            .SetValue(notification, DateTime.UtcNow.AddMinutes(-1));
        return notification;
    }
}