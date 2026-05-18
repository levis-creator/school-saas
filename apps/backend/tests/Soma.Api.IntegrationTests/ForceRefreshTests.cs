using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using StackExchange.Redis;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class ForceRefreshTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly IConnectionMultiplexer _redis;

    public ForceRefreshTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _redis = factory.Services.GetRequiredService<IConnectionMultiplexer>();
    }

    [Fact]
    public async Task Authenticated_request_returns_401_when_force_refresh_flag_set_in_redis()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var login = await LoginAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // Baseline: /me works.
        (await client.GetAsync("/me")).EnsureSuccessStatusCode();

        var (userId, schoolId) = ExtractClaims(login.AccessToken);
        var key = $"force_refresh:{userId}:{schoolId}";
        var db = _redis.GetDatabase();
        await db.StringSetAsync(key, "1");

        try
        {
            var resp = await client.GetAsync("/me");

            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
            Assert.True(resp.Headers.TryGetValues("X-Token-Refresh-Required", out var values));
            Assert.Equal("true", values!.Single());

            var body = await resp.Content.ReadAsStringAsync();
            Assert.Contains("token_refresh_required", body);
        }
        finally
        {
            await db.KeyDeleteAsync(key);
        }
    }

    [Fact]
    public async Task Force_refresh_does_not_affect_anonymous_endpoints()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var login = await LoginAsync(client);
        var (userId, schoolId) = ExtractClaims(login.AccessToken);
        var key = $"force_refresh:{userId}:{schoolId}";
        var db = _redis.GetDatabase();
        await db.StringSetAsync(key, "1");

        try
        {
            // /health/live is anonymous — middleware should pass through even
            // when the force-refresh flag is set for some other user.
            var resp = await client.GetAsync("/health/live");

            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }
        finally
        {
            await db.KeyDeleteAsync(key);
        }
    }

    private static async Task<LoginResponseDto> LoginAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoginResponseDto>())!;
    }

    private static (string UserId, string SchoolId) ExtractClaims(string accessToken)
    {
        var handler = new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler();
        var token = handler.ReadJsonWebToken(accessToken);
        var userId = token.GetClaim(Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames.Sub).Value;
        var schoolId = token.GetClaim(Soma.Common.Auth.SomaJwtClaims.SchoolId).Value;
        return (userId, schoolId);
    }
}
