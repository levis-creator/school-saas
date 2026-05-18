using Testcontainers.Redis;

namespace Soma.Api.IntegrationTests.Fixtures;

// Real Redis in tests — avoids fakes for IConnectionMultiplexer (a large
// interface) and keeps the force-refresh test honest about the production
// code path.
public sealed class RedisFixture : IAsyncLifetime
{
    private readonly RedisContainer _container = new RedisBuilder("redis:7-alpine").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        // Process-wide so Program.cs's AddSomaRedis sees the test container.
        Environment.SetEnvironmentVariable("Redis__ConnectionString", ConnectionString);
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _container.DisposeAsync();
        }
        catch
        {
            // best-effort cleanup; Ryuk sidecar sweeps stragglers
        }
    }
}
