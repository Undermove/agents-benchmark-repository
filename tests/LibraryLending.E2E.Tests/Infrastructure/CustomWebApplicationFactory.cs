using System;
using System.Linq;
using System.Net.Http;
using LibraryLending.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LibraryLending.E2E.Tests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string _emailBaseUrl;

    public CustomWebApplicationFactory(string connectionString, string emailBaseUrl)
    {
        _connectionString = connectionString;
        _emailBaseUrl = emailBaseUrl;
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace DbContext with SQL Server
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<LibraryDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<LibraryDbContext>(options => options.UseSqlServer(_connectionString));
        });

        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Inject email base URL into configuration for future implementation
            Environment.SetEnvironmentVariable("Email__BaseUrl", _emailBaseUrl);
        });

        var host = base.CreateHost(builder);

        // Ensure database is created
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        db.Database.EnsureCreated();

        return host;
    }
}
