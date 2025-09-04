using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LibraryLending.Application.Tests.UseCases.Notifications;

public class CheckOverdueLoansHandlerTests
{
    private readonly Mock<ILoanRepository> _mockLoanRepository;
    private readonly Mock<INotificationRepository> _mockNotificationRepository;
    private readonly Mock<ILogger<CheckOverdueLoansHandler>> _mockLogger;
    private readonly CheckOverdueLoansHandler _handler;

    public CheckOverdueLoansHandlerTests()
    {
        _mockLoanRepository = new Mock<ILoanRepository>();
        _mockNotificationRepository = new Mock<INotificationRepository>();
        _mockLogger = new Mock<ILogger<CheckOverdueLoansHandler>>();
        _handler = new CheckOverdueLoansHandler(
            _mockLoanRepository.Object,
            _mockNotificationRepository.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task Handle_WithNoActiveLoans_ReturnsZeroCounts()
    {
        // Arrange
        var command = new CheckOverdueLoansCommand();
        _mockLoanRepository
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan>());

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(0, result.TotalOverdueLoans);
        Assert.Equal(0, result.NewNotificationsCreated);
        Assert.Equal(0, result.ExistingNotifications);
    }

    [Fact]
    public async Task Handle_WithNonOverdueLoans_ReturnsZeroCounts()
    {
        // Arrange
        var command = new CheckOverdueLoansCommand();
        var patron = CreateTestPatron();
        var book = CreateTestBook();
        var nonOverdueLoan = CreateLoan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-5), book, patron); // Due in 9 days

        _mockLoanRepository
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { nonOverdueLoan });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(0, result.TotalOverdueLoans);
        Assert.Equal(0, result.NewNotificationsCreated);
        Assert.Equal(0, result.ExistingNotifications);
    }

    [Fact]
    public async Task Handle_WithOverdueLoansButExistingNotifications_CountsExistingCorrectly()
    {
        // Arrange
        var command = new CheckOverdueLoansCommand();
        var patron = CreateTestPatron();
        var book = CreateTestBook();
        var overdueLoan = CreateOverdueLoan(book.Id, patron.Id, book, patron);

        _mockLoanRepository
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { overdueLoan });

        _mockNotificationRepository
            .Setup(x => x.ExistsForLoanAsync(overdueLoan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalOverdueLoans);
        Assert.Equal(0, result.NewNotificationsCreated);
        Assert.Equal(1, result.ExistingNotifications);

        _mockNotificationRepository.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WithOverdueLoansAndNoExistingNotifications_CreatesNewNotifications()
    {
        // Arrange
        var command = new CheckOverdueLoansCommand();
        var patron = CreateTestPatron();
        var book = CreateTestBook();
        var overdueLoan = CreateOverdueLoan(book.Id, patron.Id, book, patron);

        _mockLoanRepository
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { overdueLoan });

        _mockNotificationRepository
            .Setup(x => x.ExistsForLoanAsync(overdueLoan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(1, result.TotalOverdueLoans);
        Assert.Equal(1, result.NewNotificationsCreated);
        Assert.Equal(0, result.ExistingNotifications);

        _mockNotificationRepository.Verify(
            x => x.AddAsync(It.Is<Notification>(n => 
                n.LoanId == overdueLoan.Id && 
                n.Email == patron.Email &&
                n.Subject == "Overdue Book Reminder"), 
                It.IsAny<CancellationToken>()),
            Times.Once);

        _mockNotificationRepository.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithMixedOverdueLoans_CountsBothNewAndExisting()
    {
        // Arrange
        var command = new CheckOverdueLoansCommand();
        var patron1 = CreateTestPatron("John Doe", "john@example.com");
        var patron2 = CreateTestPatron("Jane Smith", "jane@example.com");
        var book1 = CreateTestBook("Book 1");
        var book2 = CreateTestBook("Book 2");
        
        var overdueLoan1 = CreateOverdueLoan(book1.Id, patron1.Id, book1, patron1);
        var overdueLoan2 = CreateOverdueLoan(book2.Id, patron2.Id, book2, patron2);

        _mockLoanRepository
            .Setup(x => x.GetAllActiveLoansAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Loan> { overdueLoan1, overdueLoan2 });

        // First loan already has notification, second doesn't
        _mockNotificationRepository
            .Setup(x => x.ExistsForLoanAsync(overdueLoan1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockNotificationRepository
            .Setup(x => x.ExistsForLoanAsync(overdueLoan2.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalOverdueLoans);
        Assert.Equal(1, result.NewNotificationsCreated);
        Assert.Equal(1, result.ExistingNotifications);

        _mockNotificationRepository.Verify(
            x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static Patron CreateTestPatron(string name = "Test Patron", string email = "test@example.com")
    {
        return new Patron(name, Email.Create(email));
    }

    private static Book CreateTestBook(string title = "Test Book")
    {
        return new Book(Isbn.Create("9780000000000"), title, "Test Author", 1);
    }

    private static Loan CreateLoan(Guid bookId, Guid patronId, DateTime loanedAt, Book book, Patron patron)
    {
        var loan = new Loan(bookId, patronId, loanedAt);
        
        // Set navigation properties using reflection since they have private setters
        var bookProperty = typeof(Loan).GetProperty("Book")!;
        var patronProperty = typeof(Loan).GetProperty("Patron")!;
        bookProperty.SetValue(loan, book);
        patronProperty.SetValue(loan, patron);
        
        return loan;
    }

    private static Loan CreateOverdueLoan(Guid bookId, Guid patronId, Book book, Patron patron)
    {
        // Create a loan that is overdue (loaned 20 days ago, due 6 days ago)
        var loan = CreateLoan(bookId, patronId, DateTime.UtcNow.AddDays(-20), book, patron);
        
        // Override the due date to make it overdue
        var dueDateProperty = typeof(Loan).GetProperty("DueAt")!;
        dueDateProperty.SetValue(loan, DateTime.UtcNow.AddDays(-6));
        
        return loan;
    }
}