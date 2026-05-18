using System.Net;
using Soma.Api.IntegrationTests.Fixtures;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class HealthTests
{
    private readonly SomaWebFactory _factory;

    public HealthTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task GetHealthLive_returns_200_ok()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"ok\"", body);
    }

    [Fact]
    public async Task Health_response_carries_correlation_id_header()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.True(response.Headers.TryGetValues("X-Correlation-Id", out var values));
        Assert.NotEmpty(values!);
    }
}
