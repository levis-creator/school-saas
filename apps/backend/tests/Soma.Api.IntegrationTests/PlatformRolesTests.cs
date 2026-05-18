using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.PlatformRoles;
using Soma.Modules.Identity.Dtos.PlatformUsers;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformRolesTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;

    public PlatformRolesTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task List_returns_all_seeded_roles_with_super_admin_having_every_permission()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/roles");
        resp.EnsureSuccessStatusCode();

        var body = (await resp.Content.ReadFromJsonAsync<PlatformRolesListResponse>())!;
        Assert.Equal(5, body.Roles.Count);
        Assert.Equal(PlatformPermissionRegistry.All.Count, body.AllPermissions.Count);

        var superAdmin = body.Roles.Single(r => r.Slug == "super_admin");
        Assert.Equal(PlatformPermissionRegistry.All.Count, superAdmin.Permissions.Count);
        foreach (var code in PlatformPermissionRegistry.All)
        {
            Assert.Contains(code, superAdmin.Permissions);
        }
    }

    [Fact]
    public async Task Update_super_admin_permissions_returns_409()
    {
        using var client = await PlatformAdminClient();

        var roles = await GetRoles(client);
        var superAdmin = roles.Single(r => r.Slug == "super_admin");

        var resp = await client.PutAsJsonAsync(
            $"/platform/roles/{superAdmin.Id}/permissions",
            new UpdateRolePermissionsDto(Array.Empty<string>()));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Update_unknown_permission_code_returns_400()
    {
        using var client = await PlatformAdminClient();

        var roles = await GetRoles(client);
        var support = roles.Single(r => r.Slug == "support_agent");

        var resp = await client.PutAsJsonAsync(
            $"/platform/roles/{support.Id}/permissions",
            new UpdateRolePermissionsDto(new[] { "platform.does_not_exist" }));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Update_then_list_reflects_role_permission_change()
    {
        using var client = await PlatformAdminClient();

        var roles = await GetRoles(client);
        var support = roles.Single(r => r.Slug == "support_agent");

        var update = await client.PutAsJsonAsync(
            $"/platform/roles/{support.Id}/permissions",
            new UpdateRolePermissionsDto(new[]
            {
                PlatformPermissions.SchoolsRead,
                PlatformPermissions.AuditRead
            }));
        update.EnsureSuccessStatusCode();

        var refreshed = await GetRoles(client);
        var refreshedSupport = refreshed.Single(r => r.Slug == "support_agent");
        Assert.Equal(2, refreshedSupport.Permissions.Count);
        Assert.Contains(PlatformPermissions.SchoolsRead, refreshedSupport.Permissions);
        Assert.Contains(PlatformPermissions.AuditRead, refreshedSupport.Permissions);

        // Reset so the test is idempotent within the collection.
        var reset = await client.PutAsJsonAsync(
            $"/platform/roles/{support.Id}/permissions",
            new UpdateRolePermissionsDto(Array.Empty<string>()));
        reset.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task User_overrides_resolve_to_role_perms_plus_grants_minus_denies()
    {
        using var client = await PlatformAdminClient();

        // Create a support_agent so we can edit their overrides.
        var email = $"ops-{Guid.NewGuid():N}@soma.local";
        var create = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Perm", "Test", "support_agent", "long-enough-pwd-1234"));
        create.EnsureSuccessStatusCode();
        var user = (await create.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        // Give support_agent a baseline of audit.read.
        var roles = await GetRoles(client);
        var support = roles.Single(r => r.Slug == "support_agent");
        await client.PutAsJsonAsync(
            $"/platform/roles/{support.Id}/permissions",
            new UpdateRolePermissionsDto(new[] { PlatformPermissions.AuditRead }));

        // User gets a grant for SchoolsRead and a deny for AuditRead.
        var update = await client.PutAsJsonAsync(
            $"/platform/users/{user.Id}/permissions",
            new UpdateUserPermissionOverridesDto(new[]
            {
                new PlatformUserPermissionOverrideDto(PlatformPermissions.SchoolsRead, IsGrant: true),
                new PlatformUserPermissionOverrideDto(PlatformPermissions.AuditRead, IsGrant: false)
            }));
        update.EnsureSuccessStatusCode();

        var resp = await client.GetAsync($"/platform/users/{user.Id}/permissions");
        resp.EnsureSuccessStatusCode();
        var perms = (await resp.Content.ReadFromJsonAsync<PlatformUserPermissionsDto>())!;

        Assert.Contains(PlatformPermissions.SchoolsRead, perms.EffectivePermissions);  // granted
        Assert.DoesNotContain(PlatformPermissions.AuditRead, perms.EffectivePermissions); // denied

        // Reset support_agent permissions.
        await client.PutAsJsonAsync(
            $"/platform/roles/{support.Id}/permissions",
            new UpdateRolePermissionsDto(Array.Empty<string>()));
    }

    [Fact]
    public async Task Login_jwt_carries_effective_permissions_after_override_change()
    {
        using var admin = await PlatformAdminClient();

        // Create a fresh operator and grant them SchoolsRead via an override.
        var email = $"ops-{Guid.NewGuid():N}@soma.local";
        var password = "long-enough-pwd-1234";
        var create = await admin.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Login", "Test", "support_agent", password));
        create.EnsureSuccessStatusCode();
        var user = (await create.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        await admin.PutAsJsonAsync(
            $"/platform/users/{user.Id}/permissions",
            new UpdateUserPermissionOverridesDto(new[]
            {
                new PlatformUserPermissionOverrideDto(PlatformPermissions.SchoolsRead, IsGrant: true)
            }));

        // Log in as the operator and check the JWT response carries the perm.
        using var opClient = _factory.ClientForSubdomain("admin");
        var login = await opClient.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(email, password));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;

        Assert.Contains(PlatformPermissions.SchoolsRead, body.Permissions);
    }

    private async Task<IReadOnlyList<PlatformRoleDto>> GetRoles(HttpClient client)
    {
        var resp = await client.GetAsync("/platform/roles");
        resp.EnsureSuccessStatusCode();
        var body = (await resp.Content.ReadFromJsonAsync<PlatformRolesListResponse>())!;
        return body.Roles;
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
