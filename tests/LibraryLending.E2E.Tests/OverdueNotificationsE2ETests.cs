using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using LibraryLending.E2E.Tests.Infrastructure;
using LibraryLending.Infrastructure.Data;
using LibraryLending.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LibraryLending.E2E.Tests;

[CollectionDefinition("E2E-Collection", DisableParallelization = true)]
public class E2ECollection : ICollectionFixture<TestDatabaseFixture>, ICollectionFixture<WireMockEmailFixture> { }

[Collection("E2E-Collection")]
public class OverdueNotificationsE2ETests : IAsyncLifetime
{
    private readonly TestDatabaseFixture _dbFixture;
    private readonly WireMockEmailFixture _emailFixture;
    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    public OverdueNotificationsE2ETests(TestDatabaseFixture dbFixture, WireMockEmailFixture emailFixture)
    {
        _dbFixture = dbFixture;
        _emailFixture = emailFixture;
    }

    public Task InitializeAsync()
    {
        _factory = new CustomWebApplicationFactory(_dbFixture.ConnectionString, _emailFixture.Server.Urls.First());
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Сценарий 1: успешное уведомление")] 
    public async Task Scenario1_SuccessfulNotification()
    {
        // Arrange: create patron and book via API
        var patron = await CreatePatronAsync("Alice Smith", $"alice{Guid.NewGuid():N}@example.com");
        var book = await CreateBookAsync("9780132350884", "Clean Architecture", "Robert C. Martin", 1);

        // Arrange: create overdue loan directly via DbContext (loaned 15 days ago)
        await CreateOverdueLoanAsync(book.Id, patron.Id, DateTime.UtcNow.AddDays(-15));

        // Act: trigger daily check
        var resp = await _client.PostAsync("/api/notifications/overdue/run", content: null);

        // Assert: response ok and one email sent
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        _emailFixture.Server.LogEntries.Count().Should().Be(1);

        // Assert: history contains delivered record
        var historyResp = await _client.GetAsync($"/api/notifications/overdue/history?patronId={patron.Id}");
        historyResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await historyResp.Content.ReadAsStringAsync();
        body.Should().Contain("Delivered");
    }

    [Fact(DisplayName = "Сценарий 2: временный сбой доставки")] 
    public async Task Scenario2_TemporaryFailure()
    {
        // Arrange
        var patron = await CreatePatronAsync("Bob Brown", $"bob{Guid.NewGuid():N}@example.com");
        var book = await CreateBookAsync("9781492056812", "Designing Data-Intensive Applications", "Martin Kleppmann", 1);
        await CreateOverdueLoanAsync(book.Id, patron.Id, DateTime.UtcNow.AddDays(-20));

        _emailFixture.SetTemporaryFailureOnce();

        // Act: first run fails email
        var first = await _client.PostAsync("/api/notifications/overdue/run", null);
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        _emailFixture.Server.LogEntries.Count().Should().Be(1);

        var history1 = await _client.GetAsync($"/api/notifications/overdue/history?patronId={patron.Id}");
        (await history1.Content.ReadAsStringAsync()).Should().Contain("Pending");

        // Act: second run succeeds
        var second = await _client.PostAsync("/api/notifications/overdue/run", null);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        _emailFixture.Server.LogEntries.Count().Should().Be(2);

        var history2 = await _client.GetAsync($"/api/notifications/overdue/history?patronId={patron.Id}");
        (await history2.Content.ReadAsStringAsync()).Should().Contain("Delivered");
    }

    [Fact(DisplayName = "Сценарий 3: отсутствие дублей")] 
    public async Task Scenario3_NoDuplicates()
    {
        // Arrange
        var patron = await CreatePatronAsync("Carol White", $"carol{Guid.NewGuid():N}@example.com");
        var book = await CreateBookAsync("9780131177055", "Refactoring", "Martin Fowler", 1);
        await CreateOverdueLoanAsync(book.Id, patron.Id, DateTime.UtcNow.AddDays(-30));

        // Act: run multiple times
        for (int i = 0; i < 3; i++)
        {
            var resp = await _client.PostAsync("/api/notifications/overdue/run", null);
            resp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Assert: only one email sent
        _emailFixture.Server.LogEntries.Count().Should().Be(1);
    }

    [Fact(DisplayName = "Сценарий 4: устойчивость к перезапуску")] 
    public async Task Scenario4_ResilienceAfterRestart()
    {
        // Arrange
        var patron = await CreatePatronAsync("Dave Black", $"dave{Guid.NewGuid():N}@example.com");
        var book = await CreateBookAsync("9780201616224", "The Pragmatic Programmer", "Andrew Hunt", 1);
        await CreateOverdueLoanAsync(book.Id, patron.Id, DateTime.UtcNow.AddDays(-16));

        _emailFixture.SetTemporaryFailureOnce();

        var first = await _client.PostAsync("/api/notifications/overdue/run", null);
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        _emailFixture.Server.LogEntries.Count().Should().Be(1);

        // Simulate service restart (dispose and recreate factory with same DB and Email base URL)
        await DisposeAsync();
        await InitializeAsync();

        // Act: run again after restart
        var second = await _client.PostAsync("/api/notifications/overdue/run", null);
        second.StatusCode.Should().Be(HttpStatusCode.OK);

        // Assert: email retried and delivered
        _emailFixture.Server.LogEntries.Count().Should().Be(2);
        var history = await _client.GetAsync($"/api/notifications/overdue/history?patronId={patron.Id}");
        (await history.Content.ReadAsStringAsync()).Should().Contain("Delivered");
    }

    private async Task<(Guid Id, string FullName, string Email)> CreatePatronAsync(string fullName, string email)
    {
        var resp = await _client.PostAsJsonAsync("/api/patrons", new { FullName = fullName, Email = email });
        resp.EnsureSuccessStatusCode();
        var created = await resp.Content.ReadFromJsonAsync<PatronDtoResponse>();
        created.Should().NotBeNull();
        return (created!.Id, created.FullName, created.Email);
    }

    private async Task<(Guid Id, string Title)> CreateBookAsync(string isbn, string title, string author, int totalCopies)
    {
        var resp = await _client.PostAsJsonAsync("/api/books", new { Isbn = isbn, Title = title, Author = author, TotalCopies = totalCopies });
        resp.EnsureSuccessStatusCode();
        var created = await resp.Content.ReadFromJsonAsync<BookDtoResponse>();
        created.Should().NotBeNull();
        return (created!.Id, created.Title);
    }

    private async Task CreateOverdueLoanAsync(Guid bookId, Guid patronId, DateTime loanedAtUtc)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var book = await db.Books.FindAsync(bookId);
        var patron = await db.Patrons.FindAsync(patronId);
        book!.LoanCopy();
        var loan = new Loan(bookId, patronId, loanedAtUtc);
        db.Books.Update(book);
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
    }

    // Minimal DTOs for deserialization
    private record PatronDtoResponse(Guid Id, string FullName, string Email);
    private record BookDtoResponse(Guid Id, string Isbn, string Title, string Author, int TotalCopies, int AvailableCopies, bool IsAvailable);
}
