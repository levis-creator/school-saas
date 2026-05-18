using Testcontainers.PostgreSql;

namespace Soma.Api.IntegrationTests.Fixtures;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:15")
        .WithDatabase("soma")
        .WithUsername("soma_admin")
        .WithPassword("soma_admin_pw")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _container.DisposeAsync();
        }
        catch
        {
            // Best-effort cleanup. The Ryuk sidecar will sweep stragglers; some
            // rootless Docker setups deny the explicit remove call from xUnit.
        }
    }
}
