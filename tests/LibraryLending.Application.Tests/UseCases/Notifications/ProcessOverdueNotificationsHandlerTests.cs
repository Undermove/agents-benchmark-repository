using FluentAssertions;
using LibraryLending.Application.Services;
using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class ProcessOverdueNotificationsHandlerTests
{
    private readonly Mock<ILoanRepository> _loanRepositoryMock;
    private readonly Mock<IOverdueNotificationRepository> _notificationRepositoryMock;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<ILogger<ProcessOverdueNotificationsHandler>> _loggerMock;
    private readonly ProcessOverdueNotificationsHandler _handler;

    public ProcessOverdueNotificationsHandlerTests()
    {
        _loanRepositoryMock = new Mock<ILoanRepository>();
        _notificationRepositoryMock = new Mock<IOverdueNotificationRepository>();
        _notificationServiceMock = new Mock<INotificationService>();
        _loggerMock = new Mock<ILogger<ProcessOverdueNotificationsHandler>>();

        _handler = new ProcessOverdueNotificationsHandler(
            _loanRepositoryMock.Object,
            _notificationRepositoryMock.Object,
            _notificationServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WithOverdueLoan_ShouldCreateAndSendNotification()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20)); // 20 days ago, overdue

        // Set up navigation properties using reflection
        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        _loanRepositoryMock.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { loan });

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetFailedNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((OverdueNotification?)null);

        _notificationServiceMock.Setup(x => x.SendOverdueNotificationAsync(loan, patron, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new ProcessOverdueNotificationsCommand();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(1);
        result.FailedCount.Should().Be(0);

        _notificationRepositoryMock.Verify(x => x.AddAsync(It.IsAny<OverdueNotification>(), It.IsAny<CancellationToken>()), Times.Once);
        _notificationRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<OverdueNotification>(), It.IsAny<CancellationToken>()), Times.Once);
        _notificationServiceMock.Verify(x => x.SendOverdueNotificationAsync(loan, patron, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithExistingSentNotification_ShouldSkipLoan()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        var existingNotification = new OverdueNotification(loan.Id, patron.Id);
        existingNotification.MarkAsSent();

        _loanRepositoryMock.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { loan });

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetFailedNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingNotification);

        var command = new ProcessOverdueNotificationsCommand();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ProcessedCount.Should().Be(0);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(0);

        _notificationServiceMock.Verify(x => x.SendOverdueNotificationAsync(It.IsAny<Loan>(), It.IsAny<Patron>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithFailedNotificationService_ShouldMarkAsFailed()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        _loanRepositoryMock.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { loan });

        _notificationRepositoryMock.Setup(x => x.GetPendingNotificationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetFailedNotificationsForRetryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OverdueNotification>());

        _notificationRepositoryMock.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((OverdueNotification?)null);

        _notificationServiceMock.Setup(x => x.SendOverdueNotificationAsync(loan, patron, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new ProcessOverdueNotificationsCommand();

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(1);

        _notificationRepositoryMock.Verify(x => x.AddAsync(It.IsAny<OverdueNotification>(), It.IsAny<CancellationToken>()), Times.Once);
        _notificationRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<OverdueNotification>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}