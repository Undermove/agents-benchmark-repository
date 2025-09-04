using System.Net.Http.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using FluentAssertions;
using LibraryLending.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Testcontainers.MsSql;
using Xunit;

namespace LibraryLending.E2E.Tests;

public class OverdueNotificationsE2ETests : IAsyncLifetime
{
    private MsSqlContainer _sql = null!;
    private IContainer _wireMock = null!;
    private HttpClient _wireMockAdmin = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _sql = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .WithPassword("yourStrong(!)Password")
            .Build();

        _wireMock = new ContainerBuilder()
            .WithImage("wiremock/wiremock:3.5.4")
            .WithName($"wiremock-{Guid.NewGuid():N}")
            .WithPortBinding(8080, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8080).ForPath("/__admin")))
            .Build();

        await _sql.StartAsync();
        await _wireMock.StartAsync();

        var mappedPort = _wireMock.GetMappedPublicPort(8080);
        _wireMockAdmin = new HttpClient { BaseAddress = new Uri($"http://localhost:{mappedPort}") };

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((ctx, cfg) =>
                {
                    var dict = new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Default"] = _sql.GetConnectionString() + ";TrustServerCertificate=True",
                        ["EmailService:BaseUrl"] = $"http://localhost:{mappedPort}"
                    };
                    cfg.AddInMemoryCollection(dict!);
                });
                builder.ConfigureLogging(lb => lb.ClearProviders());
                builder.UseEnvironment("Testing");
            });

        _client = _factory.CreateClient();
        await EnsureDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        if (_wireMockAdmin is not null)
        {
            _wireMockAdmin.Dispose();
        }
        if (_wireMock is not null)
        {
            await _wireMock.StopAsync();
            await _wireMock.DisposeAsync();
        }
        if (_sql is not null)
        {
            await _sql.StopAsync();
            await _sql.DisposeAsync();
        }
    }

    private async Task EnsureDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await db.Database.MigrateAsync(); // For InMemory no-op; for SqlServer create schema
    }

    private async Task<Guid> SeedOverdueLoanAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var book = new LibraryLending.Domain.Entities.Book(
            LibraryLending.Domain.ValueObjects.Isbn.Create("9780000000001"),
            "Test Book",
            "Test Author",
            2);

        var patron = new LibraryLending.Domain.Entities.Patron(
            "Test Patron",
            LibraryLending.Domain.ValueObjects.Email.Create("patron@example.com"));

        db.Books.Add(book);
        db.Patrons.Add(patron);
        await db.SaveChangesAsync();

        // Make loanedAt 15 days ago so DueAt is yesterday
        var loanedAt = DateTime.UtcNow.AddDays(-15);
        // Decrease available copies and create loan
        book.LoanCopy();
        var loan = new LibraryLending.Domain.Entities.Loan(book.Id, patron.Id, loanedAt);

        db.Books.Update(book);
        db.Loans.Add(loan);
        await db.SaveChangesAsync();

        return loan.Id;
    }

    private async Task ConfigureWireMockAsync(int statusCode)
    {
        var mapping = new
        {
            request = new { method = "POST", urlPath = "/email/send" },
            response = new { status = statusCode }
        };
        var resp = await _wireMockAdmin.PostAsJsonAsync("/__admin/mappings", mapping);
        resp.EnsureSuccessStatusCode();
    }

    private async Task<int> GetWireMockRequestCountAsync()
    {
        var resp = await _wireMockAdmin.GetAsync("/__admin/requests");
        resp.EnsureSuccessStatusCode();
        var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("meta").GetProperty("total").GetInt32();
    }

    [Fact(DisplayName = "Сценарий 1: успешное уведомление")]
    public async Task SuccessfulNotification()
    {
        await ConfigureWireMockAsync(200);
        var loanId = await SeedOverdueLoanAsync();

        var scan = await _client.PostAsync("/api/maintenance/overdues/scan", null);
        scan.EnsureSuccessStatusCode();

        var process = await _client.PostAsync("/api/maintenance/overdues/process-queue", null);
        process.EnsureSuccessStatusCode();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var notif = await db.OverdueNotifications.FirstOrDefaultAsync(n => n.LoanId == loanId);
        notif.Should().NotBeNull();
        notif!.Status.ToString().Should().Be("Sent");

        var attempts = await db.NotificationDeliveryAttempts.Where(a => a.NotificationId == notif.Id).ToListAsync();
        attempts.Should().ContainSingle(a => a.Success);
    }

    [Fact(DisplayName = "Сценарий 2: временный сбой доставки")]
    public async Task TemporaryFailure()
    {
        await ConfigureWireMockAsync(500);
        var loanId = await SeedOverdueLoanAsync();

        await _client.PostAsync("/api/maintenance/overdues/scan", null);

        // First processing attempt fails
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        var notif = await db.OverdueNotifications.FirstOrDefaultAsync(n => n.LoanId == loanId);
        notif.Should().NotBeNull();
        notif!.Status.ToString().Should().Be("Pending");

        var attempts = await db.NotificationDeliveryAttempts.Where(a => a.NotificationId == notif.Id).ToListAsync();
        attempts.Should().ContainSingle(a => !a.Success);

        // Next time email becomes OK
        await ConfigureWireMockAsync(200);
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);

        // Now delivered
        notif = await db.OverdueNotifications.FirstOrDefaultAsync(n => n.LoanId == loanId);
        notif!.Status.ToString().Should().Be("Sent");
        (await db.NotificationDeliveryAttempts.CountAsync(a => a.NotificationId == notif.Id)).Should().BeGreaterThan(1);
    }

    [Fact(DisplayName = "Сценарий 3: отсутствие дублей")]
    public async Task NoDuplicates()
    {
        await ConfigureWireMockAsync(200);
        await SeedOverdueLoanAsync();

        // Multiple scans
        await _client.PostAsync("/api/maintenance/overdues/scan", null);
        await _client.PostAsync("/api/maintenance/overdues/scan", null);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            (await db.OverdueNotifications.CountAsync()).Should().Be(1);
        }

        // Process queue potentially multiple times
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);

        // Check only one email was sent via WireMock
        var count = await GetWireMockRequestCountAsync();
        count.Should().Be(1);
    }

    [Fact(DisplayName = "Сценарий 4: устойчивость к перезапуску")]
    public async Task ResilientToRestart()
    {
        await ConfigureWireMockAsync(500);
        var loanId = await SeedOverdueLoanAsync();

        await _client.PostAsync("/api/maintenance/overdues/scan", null);
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);

        // Dispose and recreate app (simulating restart) with same containers
        _client.Dispose();
        _factory.Dispose();

        var mappedPort = _wireMock.GetMappedPublicPort(8080);
        // Now make WireMock succeed
        await ConfigureWireMockAsync(200);

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((ctx, cfg) =>
                {
                    var dict = new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Default"] = _sql.GetConnectionString() + ";TrustServerCertificate=True",
                        ["EmailService:BaseUrl"] = $"http://localhost:{mappedPort}"
                    };
                    cfg.AddInMemoryCollection(dict!);
                });
                builder.UseEnvironment("Testing");
            });

        _client = _factory.CreateClient();

        // Process pending after restart
        await _client.PostAsync("/api/maintenance/overdues/process-queue", null);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        var notif = await db.OverdueNotifications.FirstOrDefaultAsync(n => n.LoanId == loanId);
        notif.Should().NotBeNull();
        notif!.Status.ToString().Should().Be("Sent");
    }
}
