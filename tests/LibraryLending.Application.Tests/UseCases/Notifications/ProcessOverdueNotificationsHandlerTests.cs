using FluentAssertions;
using LibraryLending.Application.Services;
using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.ValueObjects;
using Moq;
using Xunit;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class ProcessOverdueNotificationsHandlerTests
{
    private readonly Mock<ILoanRepository> _loanRepository = new();
    private readonly Mock<INotificationHistoryRepository> _notificationHistoryRepository = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly ProcessOverdueNotificationsHandler _handler;

    public ProcessOverdueNotificationsHandlerTests()
    {
        _handler = new ProcessOverdueNotificationsHandler(
            _loanRepository.Object,
            _notificationHistoryRepository.Object,
            _notificationService.Object);
    }

    [Fact]
    public async Task Handle_WhenOverdueLoansExist_ShouldSendNotifications()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));
        
        // Set up navigation properties using reflection for testing
        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        var overdueLoans = new List<Loan> { loan };

        _loanRepository.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(overdueLoans);

        _notificationHistoryRepository.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationHistory?)null);

        _notificationService.Setup(x => x.SendOverdueNotificationAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _handler.Handle(new ProcessOverdueNotificationsCommand(), CancellationToken.None);

        // Assert
        _notificationService.Verify(x => x.SendOverdueNotificationAsync(
            "john@example.com",
            "John Doe",
            "Test Book",
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _notificationHistoryRepository.Verify(x => x.AddAsync(
            It.IsAny<NotificationHistory>(),
            It.IsAny<CancellationToken>()), Times.Once);

        _notificationHistoryRepository.Verify(x => x.UpdateAsync(
            It.Is<NotificationHistory>(n => n.IsDelivered),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNotificationAlreadyDelivered_ShouldSkip()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        var existingNotification = new NotificationHistory(loan.Id, patron.Id);
        existingNotification.MarkAsDelivered();

        _loanRepository.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { loan });

        _notificationHistoryRepository.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingNotification);

        // Act
        await _handler.Handle(new ProcessOverdueNotificationsCommand(), CancellationToken.None);

        // Assert
        _notificationService.Verify(x => x.SendOverdueNotificationAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNotificationFails_ShouldMarkAsFailed()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);

        _loanRepository.Setup(x => x.GetOverdueLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { loan });

        _notificationHistoryRepository.Setup(x => x.GetByLoanIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationHistory?)null);

        _notificationService.Setup(x => x.SendOverdueNotificationAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _handler.Handle(new ProcessOverdueNotificationsCommand(), CancellationToken.None);

        // Assert
        _notificationHistoryRepository.Verify(x => x.UpdateAsync(
            It.Is<NotificationHistory>(n => !n.IsDelivered && n.RetryCount == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}