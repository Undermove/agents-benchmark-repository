using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using LibraryLending.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class SendNotificationsHandlerTests
{
    private readonly Mock<INotificationRepository> _mockNotificationRepository;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly Mock<ILogger<SendNotificationsHandler>> _mockLogger;
    private readonly SendNotificationsHandler _handler;

    public SendNotificationsHandlerTests()
    {
        _mockNotificationRepository = new Mock<INotificationRepository>();
        _mockEmailService = new Mock<IEmailService>();
        _mockLogger = new Mock<ILogger<SendNotificationsHandler>>();
        _handler = new SendNotificationsHandler(
            _mockNotificationRepository.Object,
            _mockEmailService.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task Handle_WithNoPendingNotifications_ReturnsZeroCounts()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(0, result.TotalProcessed);
        Assert.Equal(0, result.SuccessfulSent);
        Assert.Equal(0, result.Failed);
        Assert.Equal(0, result.Retries);
    }

    [Fact]
    public async Task Handle_WithPendingNotifications_SendsSuccessfully()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        var notification = CreateTestNotification();
        
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { notification });
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalProcessed);
        Assert.Equal(1, result.SuccessfulSent);
        Assert.Equal(0, result.Failed);
        Assert.Equal(0, result.Retries);

        _mockEmailService.Verify(
            x => x.SendEmailAsync(
                notification.Email,
                notification.Subject,
                notification.Body,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _mockNotificationRepository.Verify(
            x => x.UpdateAsync(It.Is<Notification>(n => n.Status == NotificationStatus.Sent), 
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithFailedEmailService_MarksNotificationAsFailed()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        var notification = CreateTestNotification();
        
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { notification });
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalProcessed);
        Assert.Equal(0, result.SuccessfulSent);
        Assert.Equal(1, result.Failed);
        Assert.Equal(0, result.Retries);

        _mockNotificationRepository.Verify(
            x => x.UpdateAsync(It.Is<Notification>(n => 
                n.Status == NotificationStatus.Failed &&
                n.AttemptCount == 1 &&
                n.NextRetryAt.HasValue), 
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithEmailServiceException_MarksNotificationAsFailed()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        var notification = CreateTestNotification();
        
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { notification });
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());

        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Email service error"));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalProcessed);
        Assert.Equal(0, result.SuccessfulSent);
        Assert.Equal(1, result.Failed);
        Assert.Equal(0, result.Retries);

        _mockNotificationRepository.Verify(
            x => x.UpdateAsync(It.Is<Notification>(n => 
                n.Status == NotificationStatus.Failed &&
                n.ErrorMessage!.Contains("Email service error")), 
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithRetryNotifications_CountsRetriesCorrectly()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        var retryNotification = CreateTestNotification();
        
        // Simulate that this notification has already failed once
        retryNotification.MarkAsFailed("Previous failure");
        
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification>());
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { retryNotification });

        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalProcessed);
        Assert.Equal(1, result.SuccessfulSent);
        Assert.Equal(0, result.Failed);
        Assert.Equal(1, result.Retries);
    }

    [Fact]
    public async Task Handle_WithMixedNotifications_ProcessesBothPendingAndRetry()
    {
        // Arrange
        var command = new SendNotificationsCommand();
        var pendingNotification = CreateTestNotification("pending@example.com");
        var retryNotification = CreateTestNotification("retry@example.com");
        retryNotification.MarkAsFailed("Previous failure");
        
        _mockNotificationRepository
            .Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { pendingNotification });
        _mockNotificationRepository
            .Setup(x => x.GetNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Notification> { retryNotification });

        // Mock email service to succeed for pending, fail for retry
        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                "pending@example.com", 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        
        _mockEmailService
            .Setup(x => x.SendEmailAsync(
                "retry@example.com", 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalProcessed);
        Assert.Equal(1, result.SuccessfulSent);
        Assert.Equal(1, result.Failed);
        Assert.Equal(1, result.Retries);

        _mockNotificationRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Notification CreateTestNotification(string email = "test@example.com")
    {
        var loanId = Guid.NewGuid();
        var testEmail = Email.Create(email);
        return new Notification(loanId, testEmail, "Test Subject", "Test Body");
    }
}