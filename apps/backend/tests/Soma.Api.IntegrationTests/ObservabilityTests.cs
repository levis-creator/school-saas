using System.Net;
using System.Text.Json;
using Soma.Api.IntegrationTests.Fixtures;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class ObservabilityTests
{
    private readonly SomaWebFactory _factory;

    public ObservabilityTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task Health_live_stays_anonymous_and_returns_status_ok()
    {
        using var client = _factory.CreateClient();

        var resp = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", body);
    }

    [Fact]
    public async Task Health_ready_probes_postgres_and_redis_and_reports_both()
    {
        using var client = _factory.CreateClient();

        var resp = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var status = doc.RootElement.GetProperty("status").GetString();
        Assert.True(status is "Healthy" or "Degraded",
            $"readiness status was {status} — expected Healthy or Degraded");

        var checks = doc.RootElement.GetProperty("checks").EnumerateArray()
            .Select(x => x.GetProperty("name").GetString())
            .ToList();
        Assert.Contains("postgres", checks);
        Assert.Contains("redis", checks);
    }

    [Fact]
    public async Task Health_live_carries_correlation_id_header()
    {
        using var client = _factory.CreateClient();

        var resp = await client.GetAsync("/health/live");

        Assert.True(resp.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.NotEmpty(values!);
    }
}
