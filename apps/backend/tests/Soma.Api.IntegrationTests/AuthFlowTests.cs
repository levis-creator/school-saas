using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AuthFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;

    public AuthFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task School_login_returns_jwt_and_refresh_token()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body.RefreshToken));
        Assert.Equal("school_owner", body.RoleSlug);
        Assert.NotEmpty(body.Permissions);
        Assert.NotEmpty(body.Features);
    }

    [Fact]
    public async Task School_login_wrong_password_returns_400()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, "wrong-password"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task School_login_without_tenant_returns_400()
    {
        // Login on the bare base domain — no school subdomain resolved.
        using var client = _factory.ClientForHost("lvh.me");

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Me_endpoint_returns_200_with_school_jwt()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var login = await LoginAsync(client, DevOwnerEmail, DevOwnerPassword);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login.AccessToken);

        var resp = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("school_owner", body.GetProperty("role_slug").GetString());
    }

    [Fact]
    public async Task Refresh_rotates_to_new_token_pair()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var first = await LoginAsync(client, DevOwnerEmail, DevOwnerPassword);

        var resp = await client.PostAsJsonAsync("/auth/refresh", new RefreshRequestDto(first.RefreshToken));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var second = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(second);
        Assert.NotEqual(first.RefreshToken, second!.RefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(second.AccessToken));

        // Original refresh token should now be revoked.
        var reuse = await client.PostAsJsonAsync("/auth/refresh", new RefreshRequestDto(first.RefreshToken));
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
    }

    [Fact]
    public async Task Platform_login_returns_platform_token()
    {
        // Platform endpoints live on a reserved subdomain (admin.).
        using var client = _factory.ClientForSubdomain("admin");

        var resp = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(PlatformAdminEmail, PlatformAdminPassword));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.Equal("super_admin", body.RoleSlug);
    }

    [Fact]
    public async Task Platform_me_requires_platform_scheme_rejects_school_jwt()
    {
        using var schoolClient = _factory.ClientForSubdomain("kilimani");
        var schoolLogin = await LoginAsync(schoolClient, DevOwnerEmail, DevOwnerPassword);

        using var platformClient = _factory.ClientForSubdomain("admin");
        platformClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", schoolLogin.AccessToken);

        var resp = await platformClient.GetAsync("/platform/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Me_requires_school_scheme_rejects_platform_jwt()
    {
        using var platformClient = _factory.ClientForSubdomain("admin");
        var platformLogin = await PlatformLoginAsync(platformClient);

        using var schoolClient = _factory.ClientForSubdomain("kilimani");
        schoolClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", platformLogin.AccessToken);

        var resp = await schoolClient.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Me_endpoint_without_token_returns_401()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private static async Task<LoginResponseDto> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoginResponseDto>())!;
    }

    private static async Task<LoginResponseDto> PlatformLoginAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(PlatformAdminEmail, PlatformAdminPassword));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoginResponseDto>())!;
    }
}
