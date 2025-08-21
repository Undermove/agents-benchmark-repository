using FluentAssertions;
using LibraryLending.Application.UseCases.Notifications.ProcessOverdueNotifications;
using LibraryLending.Domain.Entities;
using LibraryLending.Domain.ValueObjects;
using LibraryLending.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using Xunit;

namespace LibraryLending.E2E.Tests;

public class OverdueNotificationsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public OverdueNotificationsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithOverdueLoans_ShouldCreateNotifications()
    {
        // Arrange - Create test data
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        // Clear existing data
        context.OverdueNotifications.RemoveRange(context.OverdueNotifications);
        context.Loans.RemoveRange(context.Loans);
        await context.SaveChangesAsync();

        // Create test patron and book
        var patron = new Patron("Test User", Email.Create("test@example.com"));
        var book = new Book(Isbn.Create("9780134685991"), "Test Book", "Test Author", 1);
        
        context.Patrons.Add(patron);
        context.Books.Add(book);
        await context.SaveChangesAsync();

        // Create overdue loan (due 2 days ago)
        var overdueLoan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-16)); // 16 days ago, due 2 days ago
        context.Loans.Add(overdueLoan);
        await context.SaveChangesAsync();

        // Act - Trigger notification processing
        var response = await _client.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(1);
        result.SuccessfulCount.Should().BeGreaterThan(0); // May be 0 or 1 due to simulated failures

        // Verify notification was created
        var notification = await context.OverdueNotifications
            .FirstOrDefaultAsync(n => n.LoanId == overdueLoan.Id);
        
        notification.Should().NotBeNull();
        notification!.PatronId.Should().Be(patron.Id);
        notification.LoanId.Should().Be(overdueLoan.Id);
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithAlreadySentNotification_ShouldNotDuplicate()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        // Clear existing data
        context.OverdueNotifications.RemoveRange(context.OverdueNotifications);
        context.Loans.RemoveRange(context.Loans);
        await context.SaveChangesAsync();

        // Create test data
        var patron = new Patron("Test User 2", Email.Create("test2@example.com"));
        var book = new Book(Isbn.Create("9780135166307"), "Test Book 2", "Test Author 2", 1);
        
        context.Patrons.Add(patron);
        context.Books.Add(book);
        await context.SaveChangesAsync();

        var overdueLoan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-16));
        context.Loans.Add(overdueLoan);
        await context.SaveChangesAsync();

        // Create already sent notification
        var existingNotification = new OverdueNotification(overdueLoan.Id, patron.Id);
        existingNotification.MarkAsSent();
        context.OverdueNotifications.Add(existingNotification);
        await context.SaveChangesAsync();

        // Act - Process notifications twice
        await _client.PostAsync("/api/notifications/process-overdue", null);
        var response = await _client.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(0); // Should skip already sent notifications

        // Verify only one notification exists
        var notificationCount = await context.OverdueNotifications
            .CountAsync(n => n.LoanId == overdueLoan.Id);
        
        notificationCount.Should().Be(1);
    }

    [Fact]
    public async Task ProcessOverdueNotifications_WithNoOverdueLoans_ShouldProcessZero()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        // Clear existing data
        context.OverdueNotifications.RemoveRange(context.OverdueNotifications);
        context.Loans.RemoveRange(context.Loans);
        await context.SaveChangesAsync();

        // Create test data with non-overdue loan
        var patron = new Patron("Test User 3", Email.Create("test3@example.com"));
        var book = new Book(Isbn.Create("9780321356680"), "Test Book 3", "Test Author 3", 1);
        
        context.Patrons.Add(patron);
        context.Books.Add(book);
        await context.SaveChangesAsync();

        var activeLoan = new Loan(book.Id, patron.Id, DateTime.UtcNow.AddDays(-5)); // 5 days ago, not overdue yet
        context.Loans.Add(activeLoan);
        await context.SaveChangesAsync();

        // Act
        var response = await _client.PostAsync("/api/notifications/process-overdue", null);

        // Assert
        response.EnsureSuccessStatusCode();
        
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueNotificationsResult>();
        result.Should().NotBeNull();
        result!.ProcessedCount.Should().Be(0);
        result.SuccessfulCount.Should().Be(0);
        result.FailedCount.Should().Be(0);
    }
}