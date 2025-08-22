using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using Moq;
using Xunit;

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
    public async Task Handle_WhenEmailSentSuccessfully_ShouldMarkNotificationAsSent()
    {
        // Arrange
        var notification = new Notification(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "test@example.com",
            "Test Subject",
            "Test Body");

        var pendingNotifications = new List<Notification> { notification };
        var retryNotifications = new List<Notification>();

        _notificationRepositoryMock
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);

        _notificationRepositoryMock
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(retryNotifications);

        _emailServiceMock
            .Setup(x => x.SendEmailAsync("test@example.com", "Test Subject", "Test Body", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(1, result.Sent);
        Assert.Equal(0, result.Failed);
        Assert.Equal(1, result.Total);

        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.NotNull(notification.SentAt);

        _notificationRepositoryMock.Verify(
            x => x.UpdateAsync(notification, It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenEmailServiceFails_ShouldMarkNotificationAsFailed()
    {
        // Arrange
        var notification = new Notification(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "test@example.com",
            "Test Subject",
            "Test Body");

        var pendingNotifications = new List<Notification> { notification };
        var retryNotifications = new List<Notification>();

        _notificationRepositoryMock
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);

        _notificationRepositoryMock
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(retryNotifications);

        _emailServiceMock
            .Setup(x => x.SendEmailAsync("test@example.com", "Test Subject", "Test Body", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(0, result.Sent);
        Assert.Equal(1, result.Failed);
        Assert.Equal(1, result.Total);

        Assert.Equal(NotificationStatus.Pending, notification.Status);
        Assert.Equal(1, notification.AttemptCount);
        Assert.NotNull(notification.NextRetryAt);

        _notificationRepositoryMock.Verify(
            x => x.UpdateAsync(notification, It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenEmailServiceThrows_ShouldMarkNotificationAsFailed()
    {
        // Arrange
        var notification = new Notification(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "test@example.com",
            "Test Subject",
            "Test Body");

        var pendingNotifications = new List<Notification> { notification };
        var retryNotifications = new List<Notification>();

        _notificationRepositoryMock
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);

        _notificationRepositoryMock
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(retryNotifications);

        _emailServiceMock
            .Setup(x => x.SendEmailAsync("test@example.com", "Test Subject", "Test Body", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Email service error"));

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(0, result.Sent);
        Assert.Equal(1, result.Failed);
        Assert.Equal(1, result.Total);

        Assert.Equal(NotificationStatus.Pending, notification.Status);
        Assert.Equal(1, notification.AttemptCount);
        Assert.Equal("Email service error", notification.LastErrorMessage);

        _notificationRepositoryMock.Verify(
            x => x.UpdateAsync(notification, It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNoNotifications_ShouldReturnZeroResults()
    {
        // Arrange
        var pendingNotifications = new List<Notification>();
        var retryNotifications = new List<Notification>();

        _notificationRepositoryMock
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendingNotifications);

        _notificationRepositoryMock
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(retryNotifications);

        // Act
        var result = await _handler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(0, result.Sent);
        Assert.Equal(0, result.Failed);
        Assert.Equal(0, result.Total);

        _notificationRepositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}