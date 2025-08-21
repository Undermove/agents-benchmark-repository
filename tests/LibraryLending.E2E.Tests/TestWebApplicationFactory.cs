using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LibraryLending.Application.Services;
using LibraryLending.Infrastructure.Data;
using LibraryLending.Infrastructure.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace LibraryLending.E2E.Tests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder()
        .WithDatabase("librarylending_test")
        .WithUsername("test_user")
        .WithPassword("test_password")
        .Build();

    public string? EmailServiceUrl { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove all DbContext related services
            var descriptorsToRemove = services.Where(d => 
                d.ServiceType == typeof(DbContextOptions<LibraryDbContext>) ||
                d.ServiceType == typeof(LibraryDbContext) ||
                d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>) ||
                d.ImplementationType == typeof(LibraryDbContext)).ToList();

            foreach (var descriptor in descriptorsToRemove)
            {
                services.Remove(descriptor);
            }

            // Add fresh DbContext
            services.AddDbContext<LibraryDbContext>(options =>
            {
                options.UseNpgsql(_dbContainer.GetConnectionString());
            });

            // Remove hosted services
            var hostedServiceDescriptors = services.Where(d => d.ImplementationType == typeof(OverdueNotificationBackgroundService)).ToList();
            foreach (var hostedDescriptor in hostedServiceDescriptors)
            {
                services.Remove(hostedDescriptor);
            }

            // Replace email service
            var emailServiceDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IEmailService));
            if (emailServiceDescriptor != null)
            {
                services.Remove(emailServiceDescriptor);
            }

            if (!string.IsNullOrEmpty(EmailServiceUrl))
            {
                services.AddHttpClient<IEmailService, TestEmailService>(client =>
                {
                    client.BaseAddress = new Uri(EmailServiceUrl);
                });
            }

            services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        });

        builder.UseEnvironment("Testing");
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await context.Database.EnsureCreatedAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}