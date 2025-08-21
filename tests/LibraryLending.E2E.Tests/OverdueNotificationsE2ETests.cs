using FluentAssertions;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.ValueObjects;
using LibraryLending.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace LibraryLending.E2E.Tests;

public class OverdueNotificationsE2ETests : IClassFixture<TestWebApplicationFactory>, IAsyncLifetime
{
    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private WireMockServer? _emailServer;

    public OverdueNotificationsE2ETests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _emailServer = WireMockServer.Start();
        
        _emailServer
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("Email sent"));

        _factory.EmailServiceUrl = _emailServer.Url;

        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _emailServer?.Stop();
        _emailServer?.Dispose();
        await Task.CompletedTask;
    }

    [Fact]
    public async Task SendOverdueNotifications_WhenBookIsOverdue_ShouldSendNotification()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var patron = new Patron("John Doe", Email.Create("john.doe@example.com"));
        var book = new Book(Isbn.Create("978-3-16-148410-0"), "Test Book", "Test Author", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        await dbContext.SaveChangesAsync();

        var response = await _client.PostAsync("/api/notifications/send-overdue", null);

        response.IsSuccessStatusCode.Should().BeTrue();

        _emailServer.LogEntries.Should().HaveCount(1);
        var emailRequest = _emailServer.LogEntries.First();
        emailRequest.RequestMessage.Path.Should().Be("/send-email");
    }

    [Fact]
    public async Task SendOverdueNotifications_WhenEmailServiceFails_ShouldRetryLater()
    {
        _emailServer?
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500).WithBody("Service unavailable"));

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var patron = new Patron("Jane Doe", Email.Create("jane.doe@example.com"));
        var book = new Book(Isbn.Create("978-0-123-45678-9"), "Test Book 2", "Test Author 2", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        await dbContext.SaveChangesAsync();

        var response = await _client.PostAsync("/api/notifications/send-overdue", null);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.InternalServerError);

        var notificationHistory = await dbContext.OverdueNotifications
            .Where(n => n.LoanId == loan.Id && n.Status == NotificationStatus.Failed)
            .FirstOrDefaultAsync();
        
        notificationHistory.Should().NotBeNull();
    }

    [Fact]
    public async Task SendOverdueNotifications_WhenNotificationAlreadySent_ShouldNotSendDuplicate()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var patron = new Patron("Bob Smith", Email.Create("bob.smith@example.com"));
        var book = new Book(Isbn.Create("978-1-234-56789-0"), "Test Book 3", "Test Author 3", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        var existingNotification = new OverdueNotification(loan.Id, patron.Email.Value);
        existingNotification.MarkAsSent();

        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        dbContext.OverdueNotifications.Add(existingNotification);
        await dbContext.SaveChangesAsync();

        var response = await _client.PostAsync("/api/notifications/send-overdue", null);

        response.IsSuccessStatusCode.Should().BeTrue();

        _emailServer.LogEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task RetryFailedNotifications_WhenEmailServiceIsBackOnline_ShouldSendPendingNotifications()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var patron = new Patron("Alice Johnson", Email.Create("alice.johnson@example.com"));
        var book = new Book(Isbn.Create("978-9-876-54321-0"), "Test Book 4", "Test Author 4", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        var failedNotification = new OverdueNotification(loan.Id, patron.Email.Value);
        failedNotification.MarkAsFailed("Email service unavailable");

        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        dbContext.OverdueNotifications.Add(failedNotification);
        await dbContext.SaveChangesAsync();

        var response = await _client.PostAsync("/api/notifications/retry-failed", null);

        response.IsSuccessStatusCode.Should().BeTrue();

        _emailServer.LogEntries.Should().HaveCount(1);

        var updatedNotification = await dbContext.OverdueNotifications
            .FirstAsync(n => n.Id == failedNotification.Id);
        updatedNotification.Status.Should().Be(NotificationStatus.Sent);
        updatedNotification.SentAt.Should().NotBeNull();
    }

    [Fact]
    public async Task SendOverdueNotifications_AfterSystemRestart_ShouldContinueProcessingPendingNotifications()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var patron = new Patron("Charlie Brown", Email.Create("charlie.brown@example.com"));
        var book = new Book(Isbn.Create("978-5-555-55555-5"), "Test Book 5", "Test Author 5", 1);
        var loan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        var pendingNotification = new OverdueNotification(loan.Id, patron.Email.Value);

        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        dbContext.OverdueNotifications.Add(pendingNotification);
        await dbContext.SaveChangesAsync();

        var response = await _client.PostAsync("/api/notifications/process-pending", null);

        response.IsSuccessStatusCode.Should().BeTrue();

        _emailServer.LogEntries.Should().HaveCount(1);

        var updatedNotification = await dbContext.OverdueNotifications
            .FirstAsync(n => n.Id == pendingNotification.Id);
        updatedNotification.Status.Should().Be(NotificationStatus.Sent);
    }
}