using FluentAssertions;
using LibraryLending.Application.UseCases.Notifications.CheckOverdueLoans;
using LibraryLending.Application.UseCases.Notifications.ProcessNotifications;
using LibraryLending.Application.UseCases.Notifications.SendNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.Repositories;
using LibraryLending.Domain.Services;
using LibraryLending.Domain.ValueObjects;
using LibraryLending.Infrastructure.Data;
using LibraryLending.Infrastructure.Repositories;
using LibraryLending.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace LibraryLending.E2E.Tests;

public class NotificationIntegrationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly LibraryDbContext _context;

    public NotificationIntegrationTests()
    {
        var services = new ServiceCollection();

        // Add EF Core with in-memory database
        services.AddDbContext<LibraryDbContext>(options =>
            options.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}"));

        // Add repositories
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IPatronRepository, PatronRepository>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        // Add MediatR
        services.AddMediatR(typeof(CheckOverdueLoansCommand).Assembly);

        // Add mock email service
        var mockEmailService = new Mock<IEmailService>();
        mockEmailService
            .Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        services.AddSingleton(mockEmailService.Object);

        // Add logging
        services.AddLogging(builder => builder.AddConsole());

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<LibraryDbContext>();
    }

    [Fact]
    public async Task CompleteNotificationWorkflow_ShouldWorkEndToEnd()
    {
        // Arrange: Create test data with an overdue loan
        var (patronId, loanId) = await CreateOverdueLoanAsync();

        // Act: Process notifications
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new ProcessNotificationsCommand());

        // Assert: Verify the complete workflow
        result.Should().NotBeNull();
        result.CheckResult.OverdueLoansProcessed.Should().Be(1);
        result.CheckResult.NotificationsCreated.Should().Be(1);
        result.SendResult.NotificationsSent.Should().Be(1);
        result.SendResult.NotificationsFailed.Should().Be(0);

        // Verify notification was created and sent
        var notificationRepo = _serviceProvider.GetRequiredService<INotificationRepository>();
        var notification = await notificationRepo.GetByLoanIdAsync(loanId);
        
        notification.Should().NotBeNull();
        notification!.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAt.Should().NotBeNull();
        notification.AttemptCount.Should().Be(0); // Should be 0 since it was sent successfully on first attempt
    }

    [Fact]
    public async Task CheckOverdueLoans_ShouldCreateNotificationsForOverdueLoans()
    {
        // Arrange: Create multiple overdue loans
        var (patron1Id, loan1Id) = await CreateOverdueLoanAsync();
        var (patron2Id, loan2Id) = await CreateOverdueLoanAsync();

        // Act: Check for overdue loans
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new CheckOverdueLoansCommand());

        // Assert: Verify notifications were created
        result.OverdueLoansProcessed.Should().Be(2);
        result.NotificationsCreated.Should().Be(2);

        // Verify notifications exist in database
        var notificationRepo = _serviceProvider.GetRequiredService<INotificationRepository>();
        var notification1 = await notificationRepo.GetByLoanIdAsync(loan1Id);
        var notification2 = await notificationRepo.GetByLoanIdAsync(loan2Id);

        notification1.Should().NotBeNull();
        notification2.Should().NotBeNull();
        notification1!.Status.Should().Be(NotificationStatus.Pending);
        notification2!.Status.Should().Be(NotificationStatus.Pending);
    }

    [Fact]
    public async Task SendNotifications_ShouldSendPendingNotifications()
    {
        // Arrange: Create an overdue loan and notification
        var (patronId, loanId) = await CreateOverdueLoanAsync();
        
        // Create notification first
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new CheckOverdueLoansCommand());

        // Act: Send notifications
        var result = await mediator.Send(new SendNotificationsCommand());

        // Assert: Verify notification was sent
        result.NotificationsSent.Should().Be(1);
        result.NotificationsFailed.Should().Be(0);

        // Verify notification status
        var notificationRepo = _serviceProvider.GetRequiredService<INotificationRepository>();
        var notification = await notificationRepo.GetByLoanIdAsync(loanId);
        
        notification!.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task DuplicateNotifications_ShouldNotBeCreated()
    {
        // Arrange: Create an overdue loan
        var (patronId, loanId) = await CreateOverdueLoanAsync();

        // Act: Run check multiple times
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        
        var result1 = await mediator.Send(new CheckOverdueLoansCommand());
        var result2 = await mediator.Send(new CheckOverdueLoansCommand());
        var result3 = await mediator.Send(new CheckOverdueLoansCommand());

        // Assert: Only one notification should be created
        result1.NotificationsCreated.Should().Be(1);
        result2.NotificationsCreated.Should().Be(0); // Should be 0 because notification already exists
        result3.NotificationsCreated.Should().Be(0); // Should be 0 because notification already exists

        // Verify only one notification exists
        var notificationRepo = _serviceProvider.GetRequiredService<INotificationRepository>();
        var notification = await notificationRepo.GetByLoanIdAsync(loanId);
        
        notification.Should().NotBeNull();
    }

    [Fact]
    public async Task EmailServiceFailure_ShouldMarkNotificationAsFailed()
    {
        // Arrange: Create an overdue loan
        var (patronId, loanId) = await CreateOverdueLoanAsync();
        
        // Create notification first
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new CheckOverdueLoansCommand());

        // Replace email service with failing mock in the same service provider
        var failingEmailService = new Mock<IEmailService>();
        failingEmailService
            .Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Create a new handler with the failing email service
        var notificationRepo = _serviceProvider.GetRequiredService<INotificationRepository>();
        var sendHandler = new SendNotificationsHandler(notificationRepo, failingEmailService.Object);

        // Act: Try to send notifications with failing service
        var result = await sendHandler.Handle(new SendNotificationsCommand(), CancellationToken.None);

        // Assert: Verify notification failed
        result.NotificationsSent.Should().Be(0);
        result.NotificationsFailed.Should().Be(1);

        // Verify notification status in database
        var notification = await notificationRepo.GetByLoanIdAsync(loanId);
        notification!.Status.Should().Be(NotificationStatus.Failed);
        notification.AttemptCount.Should().Be(1);
        notification.NextRetryAt.Should().NotBeNull();
    }

    private async Task<(Guid patronId, Guid loanId)> CreateOverdueLoanAsync()
    {
        // Create a patron
        var patron = new Patron(
            $"Test Patron {Guid.NewGuid():N}",
            Email.Create($"test{Guid.NewGuid():N}@example.com"));
        
        // Create a book
        var book = new Book(
            Isbn.Create($"978{Random.Shared.Next(1000000000, 1999999999)}"),
            $"Test Book {Guid.NewGuid():N}",
            $"Test Author {Guid.NewGuid():N}",
            1);

        _context.Patrons.Add(patron);
        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Create an overdue loan (due yesterday)
        var loan = new Loan(
            book.Id,
            patron.Id,
            DateTime.UtcNow.AddDays(-15)); // Loaned 15 days ago, due yesterday

        _context.Loans.Add(loan);
        await _context.SaveChangesAsync();

        return (patron.Id, loan.Id);
    }

    public void Dispose()
    {
        _context?.Dispose();
        _serviceProvider?.Dispose();
    }
}