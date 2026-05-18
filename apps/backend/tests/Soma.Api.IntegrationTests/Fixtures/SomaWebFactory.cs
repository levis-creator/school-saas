using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Soma.Api.IntegrationTests.TestControllers;

namespace Soma.Api.IntegrationTests.Fixtures;

public sealed class SomaWebFactory : WebApplicationFactory<Program>
{
    private SeededPostgresFixture? _pg;
    private RedisFixture? _redis;

    // The factory's host is created lazily on first .Services access and
    // remembered for the lifetime of the test collection. Tests must call
    // Bind with the same fixtures before that point — passing both makes the
    // Redis-backed force-refresh middleware exercisable across all tests.
    public void Bind(SeededPostgresFixture pg, RedisFixture redis)
    {
        _pg = pg;
        _redis = redis;
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        if (_pg is null || _redis is null)
        {
            throw new InvalidOperationException(
                "SomaWebFactory must be bound to a SeededPostgresFixture and RedisFixture before use.");
        }

        // ConfigureAppConfiguration runs AFTER appsettings.Testing.json so the
        // in-memory overrides win when their keys collide.
        builder.ConfigureAppConfiguration(c => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Soma"] = _pg.AppConnectionString,
            ["ConnectionStrings:SomaPlatform"] = _pg.AdminConnectionString,
            ["ConnectionStrings:SomaMigrations"] = _pg.AdminConnectionString,
            ["Tenancy:BaseDomain"] = "lvh.me",
            ["Redis:ConnectionString"] = _redis.ConnectionString,
        }));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Surface test-only controllers (e.g. TestSecuredController) so we
            // can exercise policy attributes without polluting the production
            // controller surface.
            services.AddControllers().AddApplicationPart(typeof(TestSecuredController).Assembly);
        });
    }

    public HttpClient ClientForSubdomain(string subdomain) =>
        CreateDefaultClient(new Uri($"http://{subdomain}.lvh.me:5000"));

    public HttpClient ClientForHost(string host) =>
        CreateDefaultClient(new Uri($"http://{host}:5000"));
}
