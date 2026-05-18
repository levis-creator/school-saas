using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.PlatformRoles;
using Soma.Modules.Identity.Dtos.PlatformUsers;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformRolesCrudTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;

    public PlatformRolesCrudTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task List_marks_seeded_roles_as_system()
    {
        using var client = await PlatformAdminClient();

        var roles = await GetRoles(client);
        Assert.All(roles, r => Assert.True(r.IsSystem,
            $"Seeded role '{r.Slug}' should be IsSystem=true"));
    }

    [Fact]
    public async Task Create_then_list_includes_new_role_with_isSystem_false()
    {
        using var client = await PlatformAdminClient();

        var name = $"Auditor {Guid.NewGuid():N}";
        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(
            Name: name,
            Description: "Read-only auditor",
            Permissions: new[] { PlatformPermissions.AuditRead }));

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var role = (await create.Content.ReadFromJsonAsync<PlatformRoleDto>())!;
        Assert.False(role.IsSystem);
        Assert.Equal(name, role.Name);
        Assert.Contains(PlatformPermissions.AuditRead, role.Permissions);

        var refreshed = await GetRoles(client);
        var found = refreshed.Single(r => r.Id == role.Id);
        Assert.Contains(PlatformPermissions.AuditRead, found.Permissions);
    }

    [Fact]
    public async Task Create_with_duplicate_slug_returns_409()
    {
        using var client = await PlatformAdminClient();

        // Seeded slug "Super Admin" → super_admin already exists.
        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(
            Name: "Super Admin", Description: null, Permissions: null));

        Assert.Equal(HttpStatusCode.Conflict, create.StatusCode);
    }

    [Fact]
    public async Task Create_with_unknown_permission_returns_400()
    {
        using var client = await PlatformAdminClient();

        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(
            Name: $"Bogus {Guid.NewGuid():N}",
            Description: null,
            Permissions: new[] { "platform.does_not_exist" }));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
    }

    [Fact]
    public async Task Update_renames_custom_role_and_refuses_system_rename()
    {
        using var client = await PlatformAdminClient();

        var initial = $"Editable {Guid.NewGuid():N}";
        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(initial, null, null));
        create.EnsureSuccessStatusCode();
        var role = (await create.Content.ReadFromJsonAsync<PlatformRoleDto>())!;

        var renamed = $"{initial} v2";
        var update = await client.PutAsJsonAsync($"/platform/roles/{role.Id}", new UpdatePlatformRoleDto(renamed, "Updated desc"));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = (await update.Content.ReadFromJsonAsync<PlatformRoleDto>())!;
        Assert.Equal(renamed, updated.Name);
        Assert.Equal("Updated desc", updated.Description);

        // System role rename should fail.
        var roles = await GetRoles(client);
        var supportAgent = roles.Single(r => r.Slug == "support_agent");
        var systemUpdate = await client.PutAsJsonAsync(
            $"/platform/roles/{supportAgent.Id}",
            new UpdatePlatformRoleDto("Renamed", null));
        Assert.Equal(HttpStatusCode.Conflict, systemUpdate.StatusCode);
    }

    [Fact]
    public async Task Delete_succeeds_on_empty_custom_role_and_fails_on_system()
    {
        using var client = await PlatformAdminClient();

        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(
            $"Disposable {Guid.NewGuid():N}", null, null));
        create.EnsureSuccessStatusCode();
        var role = (await create.Content.ReadFromJsonAsync<PlatformRoleDto>())!;

        var del = await client.DeleteAsync($"/platform/roles/{role.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        // System role delete should fail.
        var roles = await GetRoles(client);
        var supportAgent = roles.Single(r => r.Slug == "support_agent");
        var systemDel = await client.DeleteAsync($"/platform/roles/{supportAgent.Id}");
        Assert.Equal(HttpStatusCode.Conflict, systemDel.StatusCode);
    }

    [Fact]
    public async Task Delete_refuses_when_operators_have_role_assigned()
    {
        using var client = await PlatformAdminClient();

        var roleName = $"Investigator {Guid.NewGuid():N}";
        var create = await client.PostAsJsonAsync("/platform/roles", new CreatePlatformRoleDto(roleName, null, null));
        create.EnsureSuccessStatusCode();
        var role = (await create.Content.ReadFromJsonAsync<PlatformRoleDto>())!;

        // Spawn an operator on the custom role. Use the role's slug.
        var email = $"op-{Guid.NewGuid():N}@soma.local";
        var createUser = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Op", "Erator", role.Slug, "long-enough-pwd-1234"));
        createUser.EnsureSuccessStatusCode();

        // Now the delete must refuse.
        var del = await client.DeleteAsync($"/platform/roles/{role.Id}");
        Assert.Equal(HttpStatusCode.Conflict, del.StatusCode);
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
