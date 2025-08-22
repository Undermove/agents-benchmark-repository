using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.ValueObjects;
using Moq;
using Xunit;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class CheckOverdueLoansHandlerTests
{
    private readonly Mock<ILoanRepository> _loanRepositoryMock;
    private readonly Mock<INotificationRepository> _notificationRepositoryMock;
    private readonly CheckOverdueLoansHandler _handler;

    public CheckOverdueLoansHandlerTests()
    {
        _loanRepositoryMock = new Mock<ILoanRepository>();
        _notificationRepositoryMock = new Mock<INotificationRepository>();
        _handler = new CheckOverdueLoansHandler(_loanRepositoryMock.Object, _notificationRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WhenOverdueLoansExist_ShouldCreateNotifications()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var overdueDate = DateTime.UtcNow.AddDays(-5);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));
        
        // Set navigation properties using reflection for testing
        typeof(Loan).GetProperty("Patron")?.SetValue(loan, patron);
        typeof(Loan).GetProperty("Book")?.SetValue(loan, book);

        var loans = new List<Loan> { loan };

        _loanRepositoryMock
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);

        _notificationRepositoryMock
            .Setup(x => x.ExistsForLoanAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(1, result.OverdueLoansFound);
        Assert.Equal(1, result.NotificationsCreated);

        _notificationRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WhenNotificationAlreadyExists_ShouldNotCreateDuplicate()
    {
        // Arrange
        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        var overdueDate = DateTime.UtcNow.AddDays(-5);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));
        
        // Set navigation properties using reflection for testing
        typeof(Loan).GetProperty("Patron")?.SetValue(loan, patron);
        typeof(Loan).GetProperty("Book")?.SetValue(loan, book);

        var loans = new List<Loan> { loan };

        _loanRepositoryMock
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);

        _notificationRepositoryMock
            .Setup(x => x.ExistsForLoanAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(1, result.OverdueLoansFound);
        Assert.Equal(0, result.NotificationsCreated);

        _notificationRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNoOverdueLoans_ShouldNotCreateNotifications()
    {
        // Arrange
        var loans = new List<Loan>();

        _loanRepositoryMock
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        Assert.Equal(0, result.OverdueLoansFound);
        Assert.Equal(0, result.NotificationsCreated);

        _notificationRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationRepositoryMock.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
}