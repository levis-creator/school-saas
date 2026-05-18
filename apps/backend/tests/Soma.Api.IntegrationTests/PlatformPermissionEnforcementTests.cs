using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.PlatformUsers;

namespace Soma.Api.IntegrationTests;

// End-to-end proof that policy-based authorisation on the platform endpoints
// actually consults the JWT's permission claims. We log in as a non-super
// operator with a known role (which has known default permissions via the
// seeder) and exercise endpoints they SHOULD be allowed to hit vs ones they
// SHOULDN'T.
[Collection("Soma")]
public sealed class PlatformPermissionEnforcementTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;

    public PlatformPermissionEnforcementTests(
        SomaWebFactory factory,
        SeededPostgresFixture pg,
        RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task SupportAgent_can_read_schools_but_cannot_write()
    {
        // support_agent default perms include schools.read + impersonate +
        // audit.read but NOT schools.write or users.write.
        using var operatorClient = await SupportAgentClient();

        var schoolsList = await operatorClient.GetAsync("/platform/schools");
        Assert.Equal(HttpStatusCode.OK, schoolsList.StatusCode);

        var suspendAttempt = await operatorClient.PostAsJsonAsync(
            $"/platform/schools/{Guid.NewGuid()}/suspend",
            new { reason = "Try me" });
        Assert.Equal(HttpStatusCode.Forbidden, suspendAttempt.StatusCode);
    }

    [Fact]
    public async Task SupportAgent_cannot_create_or_deactivate_operators()
    {
        using var operatorClient = await SupportAgentClient();

        var createAttempt = await operatorClient.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            $"x-{Guid.NewGuid():N}@soma.local", "X", "Y", "support_agent", "long-enough-pwd-1234"));
        Assert.Equal(HttpStatusCode.Forbidden, createAttempt.StatusCode);

        var deactivateAttempt = await operatorClient.DeleteAsync($"/platform/users/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, deactivateAttempt.StatusCode);
    }

    [Fact]
    public async Task SupportAgent_can_read_audit_but_cannot_export()
    {
        // support_agent default perms include audit.read but NOT audit.export.
        using var operatorClient = await SupportAgentClient();

        var listResp = await operatorClient.GetAsync("/platform/audit-log");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

        var exportResp = await operatorClient.GetAsync("/platform/audit-log/export");
        Assert.Equal(HttpStatusCode.Forbidden, exportResp.StatusCode);
    }

    [Fact]
    public async Task SupportAgent_cannot_view_or_edit_roles()
    {
        // support_agent has no roles.read / roles.write by default.
        using var operatorClient = await SupportAgentClient();

        var rolesList = await operatorClient.GetAsync("/platform/roles");
        Assert.Equal(HttpStatusCode.Forbidden, rolesList.StatusCode);
    }

    [Fact]
    public async Task SuperAdmin_can_hit_every_endpoint()
    {
        using var admin = await PlatformAdminClient();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/platform/schools")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/platform/stats")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/platform/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/platform/audit-log")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/platform/roles")).StatusCode);
    }

    [Fact]
    public async Task Operator_granted_extra_perm_via_override_can_now_call_write()
    {
        // Issue a brand-new support_agent and grant them schools.write via
        // per-user override. After re-login, the suspend endpoint should
        // accept the operator's token (the school doesn't exist so we expect
        // a downstream 404, not 403 — the point is the authz layer passed).
        using var admin = await PlatformAdminClient();

        var email = $"writer-{Guid.NewGuid():N}@soma.local";
        var password = "long-enough-pwd-1234";
        var create = await admin.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Write", "Granted", "support_agent", password));
        create.EnsureSuccessStatusCode();
        var operatorUser = (await create.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        await admin.PutAsJsonAsync(
            $"/platform/users/{operatorUser.Id}/permissions",
            new
            {
                overrides = new[]
                {
                    new { permissionCode = "platform.schools.write", isGrant = true }
                }
            });

        using var opClient = _factory.ClientForSubdomain("admin");
        var login = await opClient.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(email, password));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        opClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);

        var suspend = await opClient.PostAsJsonAsync(
            $"/platform/schools/{Guid.NewGuid()}/suspend",
            new { reason = "Authorised by override" });

        // Authz layer passed → handler ran → service raised NotFoundException
        // → exception middleware returns 404. The point is it's NOT 403.
        Assert.NotEqual(HttpStatusCode.Forbidden, suspend.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, suspend.StatusCode);
    }

    private async Task<HttpClient> SupportAgentClient()
    {
        using var admin = await PlatformAdminClient();
        var email = $"sup-{Guid.NewGuid():N}@soma.local";
        var password = "long-enough-pwd-1234";
        var create = await admin.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Sup", "Port", "support_agent", password));
        create.EnsureSuccessStatusCode();

        var client = _factory.ClientForSubdomain("admin");
        var login = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(email, password));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task<HttpClient> PlatformAdminClient()
    {
        var client = _factory.ClientForSubdomain("admin");
        var login = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(PlatformAdminEmail, PlatformAdminPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }
}
