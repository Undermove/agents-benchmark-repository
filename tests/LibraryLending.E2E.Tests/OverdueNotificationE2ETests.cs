using FluentAssertions;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.ValueObjects;
using LibraryLending.Infrastructure.Data;
using LibraryLending.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace LibraryLending.E2E.Tests;

public class OverdueNotificationE2ETests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer;
    private readonly WireMockServer _emailServer;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private LibraryDbContext _dbContext = null!;

    public OverdueNotificationE2ETests()
    {
        _dbContainer = new PostgreSqlBuilder()
            .WithImage("postgres:15")
            .WithDatabase("librarytest")
            .WithUsername("testuser")
            .WithPassword("testpass")
            .Build();

        _emailServer = WireMockServer.Start();
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
        
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _dbContainer.GetConnectionString());
        Environment.SetEnvironmentVariable("EmailSettings__BaseUrl", _emailServer.Url);
        
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
            });

        _client = _factory.CreateClient();
        
        using var scope = _factory.Services.CreateScope();
        _dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await _dbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        await _dbContainer.DisposeAsync();
        _emailServer?.Stop();
        _emailServer?.Dispose();
    }

    [Fact]
    public async Task DailyCheck_WhenBookIsOverdue_ShouldSendNotification()
    {
        // Arrange
        _emailServer
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        var patron = new Patron("John Doe", Email.Create("john@example.com"));
        var book = new Book("Test Book", "Test Author", Isbn.Create("9780134685991"));
        var overdueDate = DateTime.UtcNow.AddDays(-1);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        
        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.PostAsync("/api/notifications/check-overdue", null);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        
        _emailServer.LogEntries.Should().HaveCount(1);
        var logEntry = _emailServer.LogEntries.First();
        logEntry.RequestMessage.Path.Should().Be("/send-email");
    }

    [Fact]
    public async Task DailyCheck_WhenEmailServiceFails_ShouldRetryLater()
    {
        // Arrange
        _emailServer
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(500));

        var patron = new Patron("Jane Doe", Email.Create("jane@example.com"));
        var book = new Book("Test Book 2", "Test Author 2", Isbn.Create("9780135166307"));
        var overdueDate = DateTime.UtcNow.AddDays(-1);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        
        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.PostAsync("/api/notifications/check-overdue", null);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        
        // Check that notification is marked for retry
        var notifications = dbContext.OverdueNotifications.Where(n => n.LoanId == loan.Id).ToList();
        notifications.Should().HaveCount(1);
        notifications.First().Status.Should().Be(NotificationStatus.PendingRetry);
    }

    [Fact]
    public async Task DailyCheck_WhenNotificationAlreadySent_ShouldNotDuplicate()
    {
        // Arrange
        _emailServer
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        var patron = new Patron("Bob Smith", Email.Create("bob@example.com"));
        var book = new Book("Test Book 3", "Test Author 3", Isbn.Create("9781617295980"));
        var overdueDate = DateTime.UtcNow.AddDays(-1);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        
        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        
        // Add existing notification
        var existingNotification = new OverdueNotification(loan.Id, patron.Email.Value);
        existingNotification.MarkAsSent(DateTime.UtcNow);
        dbContext.OverdueNotifications.Add(existingNotification);
        
        await dbContext.SaveChangesAsync();

        // Act
        var response = await _client.PostAsync("/api/notifications/check-overdue", null);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        
        // Should not send another email
        _emailServer.LogEntries.Should().BeEmpty();
        
        var notifications = dbContext.OverdueNotifications.Where(n => n.LoanId == loan.Id).ToList();
        notifications.Should().HaveCount(1);
        notifications.First().Status.Should().Be(NotificationStatus.Sent);
    }

    [Fact]
    public async Task RetryNotifications_WhenServiceRestored_ShouldSendPendingNotifications()
    {
        // Arrange
        var patron = new Patron("Alice Johnson", Email.Create("alice@example.com"));
        var book = new Book("Test Book 4", "Test Author 4", Isbn.Create("9780321958679"));
        var overdueDate = DateTime.UtcNow.AddDays(-1);
        var loan = new Loan(book.Id, patron.Id, overdueDate.AddDays(-14));

        await using var scope = _factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        
        dbContext.Patrons.Add(patron);
        dbContext.Books.Add(book);
        dbContext.Loans.Add(loan);
        
        // Add failed notification
        var failedNotification = new OverdueNotification(loan.Id, patron.Email.Value);
        failedNotification.MarkAsFailed("Email service unavailable");
        dbContext.OverdueNotifications.Add(failedNotification);
        
        await dbContext.SaveChangesAsync();

        // Setup email service to work
        _emailServer
            .Given(Request.Create().WithPath("/send-email").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200));

        // Act
        var response = await _client.PostAsync("/api/notifications/retry-failed", null);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        
        _emailServer.LogEntries.Should().HaveCount(1);
        
        await dbContext.Entry(failedNotification).ReloadAsync();
        failedNotification.Status.Should().Be(NotificationStatus.Sent);
    }
}