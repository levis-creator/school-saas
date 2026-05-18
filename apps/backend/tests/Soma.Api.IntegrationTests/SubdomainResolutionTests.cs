using System.Net;
using Soma.Api.IntegrationTests.Fixtures;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class SubdomainResolutionTests
{
    private readonly SomaWebFactory _factory;

    public SubdomainResolutionTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task Known_subdomain_resolves_to_200()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Unknown_subdomain_returns_404_school_not_found()
    {
        using var client = _factory.ClientForSubdomain("nonexistent");

        var resp = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("school_not_found", body);
    }

    [Fact]
    public async Task Reserved_subdomain_passes_through_without_tenant()
    {
        using var client = _factory.ClientForSubdomain("admin");

        var resp = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Base_domain_without_subdomain_passes_through()
    {
        using var client = _factory.ClientForHost("lvh.me");

        var resp = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}
