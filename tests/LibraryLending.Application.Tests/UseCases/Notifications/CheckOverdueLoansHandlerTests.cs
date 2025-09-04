using FluentAssertions;
using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.ValueObjects;
using Moq;
using System.Reflection;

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
    public async Task Handle_WithNoOverdueLoans_ShouldReturnZeroResults()
    {
        // Arrange
        var loans = new List<Loan>();
        _loanRepositoryMock.Setup(x => x.GetActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        result.OverdueLoansProcessed.Should().Be(0);
        result.NotificationsCreated.Should().Be(0);
        _notificationRepositoryMock.Verify(x => x.Add(It.IsAny<Notification>()), Times.Never);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithOverdueLoansButExistingNotifications_ShouldNotCreateDuplicates()
    {
        // Arrange
        var patron = CreateTestPatron();
        var book = CreateTestBook();
        var overdueLoan = CreateOverdueLoan(book, patron);
        var loans = new List<Loan> { overdueLoan };

        _loanRepositoryMock.Setup(x => x.GetActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);
        _notificationRepositoryMock.Setup(x => x.ExistsForLoanAsync(overdueLoan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        result.OverdueLoansProcessed.Should().Be(1);
        result.NotificationsCreated.Should().Be(0);
        _notificationRepositoryMock.Verify(x => x.Add(It.IsAny<Notification>()), Times.Never);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WithNewOverdueLoans_ShouldCreateNotifications()
    {
        // Arrange
        var patron = CreateTestPatron();
        var book = CreateTestBook();
        var overdueLoan = CreateOverdueLoan(book, patron);
        var loans = new List<Loan> { overdueLoan };

        _loanRepositoryMock.Setup(x => x.GetActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);
        _notificationRepositoryMock.Setup(x => x.ExistsForLoanAsync(overdueLoan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        result.OverdueLoansProcessed.Should().Be(1);
        result.NotificationsCreated.Should().Be(1);
        _notificationRepositoryMock.Verify(x => x.Add(It.Is<Notification>(n => 
            n.LoanId == overdueLoan.Id &&
            n.Email == patron.Email.Value &&
            n.Subject == "Overdue Book Reminder" &&
            n.Status == NotificationStatus.Pending)), Times.Once);
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithMultipleOverdueLoans_ShouldCreateMultipleNotifications()
    {
        // Arrange
        var patron1 = CreateTestPatron();
        var patron2 = CreateTestPatron();
        var book1 = CreateTestBook();
        var book2 = CreateTestBook();
        var overdueLoan1 = CreateOverdueLoan(book1, patron1);
        var overdueLoan2 = CreateOverdueLoan(book2, patron2);
        var loans = new List<Loan> { overdueLoan1, overdueLoan2 };

        _loanRepositoryMock.Setup(x => x.GetActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);
        _notificationRepositoryMock.Setup(x => x.ExistsForLoanAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        result.OverdueLoansProcessed.Should().Be(2);
        result.NotificationsCreated.Should().Be(2);
        _notificationRepositoryMock.Verify(x => x.Add(It.IsAny<Notification>()), Times.Exactly(2));
        _notificationRepositoryMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WithMixOfOverdueAndCurrentLoans_ShouldOnlyProcessOverdue()
    {
        // Arrange
        var patron = CreateTestPatron();
        var book1 = CreateTestBook();
        var book2 = CreateTestBook();
        var overdueLoan = CreateOverdueLoan(book1, patron);
        var currentLoan = CreateCurrentLoan(book2, patron);
        var loans = new List<Loan> { overdueLoan, currentLoan };

        _loanRepositoryMock.Setup(x => x.GetActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(loans);
        _notificationRepositoryMock.Setup(x => x.ExistsForLoanAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(new CheckOverdueLoansCommand(), CancellationToken.None);

        // Assert
        result.OverdueLoansProcessed.Should().Be(1);
        result.NotificationsCreated.Should().Be(1);
        _notificationRepositoryMock.Verify(x => x.Add(It.Is<Notification>(n => n.LoanId == overdueLoan.Id)), Times.Once);
    }

    private static Patron CreateTestPatron()
    {
        return new Patron(
            $"Test Patron {Guid.NewGuid():N}",
            Email.Create($"test{Guid.NewGuid():N}@example.com"));
    }

    private static Book CreateTestBook()
    {
        return new Book(
            Isbn.Create($"978{Random.Shared.Next(1000000000, 1999999999)}"),
            $"Test Book {Guid.NewGuid():N}",
            $"Test Author {Guid.NewGuid():N}",
            1);
    }

    private static Loan CreateOverdueLoan(Book book, Patron patron)
    {
        // Create a loan that was made 20 days ago (6 days overdue since loan period is 14 days)
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));
        
        // Set navigation properties for testing
        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);
        
        return loan;
    }

    private static Loan CreateCurrentLoan(Book book, Patron patron)
    {
        // Create a loan that was made 5 days ago (still has 9 days left)
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-5));
        
        // Set navigation properties for testing
        typeof(Loan).GetProperty("Book")!.SetValue(loan, book);
        typeof(Loan).GetProperty("Patron")!.SetValue(loan, patron);
        
        return loan;
    }
}