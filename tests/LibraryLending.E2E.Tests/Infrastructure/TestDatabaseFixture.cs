using System;
using System.Threading.Tasks;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace LibraryLending.E2E.Tests.Infrastructure;

public class TestDatabaseFixture : IAsyncLifetime
{
    public const string SaPassword = "Your_strong_password123!";
    private TestcontainersContainer? _container;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        // Use Azure SQL Edge for ARM compatibility on macOS (Apple Silicon)
        // Env vars per image docs: ACCEPT_EULA=1, SA_PASSWORD
        _container = new TestcontainersBuilder<TestcontainersContainer>()
            .WithImage("mcr.microsoft.com/azure-sql-edge:latest")
            .WithEnvironment("ACCEPT_EULA", "1")
            .WithEnvironment("SA_PASSWORD", SaPassword)
            .WithPortBinding(0, 1433)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(1433))
            .Build();

        await _container.StartAsync();

        var host = _container.Hostname;
        var port = _container.GetMappedPublicPort(1433);

        ConnectionString = $"Server={host},{port};User Id=sa;Password={SaPassword};Encrypt=False;TrustServerCertificate=True";
    }

    public async Task DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }
}
