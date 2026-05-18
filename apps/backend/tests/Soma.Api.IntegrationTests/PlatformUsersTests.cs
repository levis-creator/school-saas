using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.PlatformUsers;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformUsersTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformUsersTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task List_returns_seeded_super_admin()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/users");
        resp.EnsureSuccessStatusCode();

        var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformUserListItemDto>>())!;
        Assert.Contains(page.Items, u => u.Email == PlatformAdminEmail && u.RoleSlug == "super_admin");
    }

    [Fact]
    public async Task Create_then_list_includes_new_operator()
    {
        using var client = await PlatformAdminClient();

        var email = $"ops-{Guid.NewGuid():N}@soma.local";
        var resp = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            Email: email,
            FirstName: "Test",
            LastName: "Operator",
            RoleSlug: "support_agent",
            Password: "long-enough-pwd-1234"));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var created = (await resp.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;
        Assert.Equal(email, created.Email);
        Assert.Equal("support_agent", created.RoleSlug);
        Assert.Equal(UserStatus.Active, created.Status);

        var listResp = await client.GetAsync("/platform/users?search=" + Uri.EscapeDataString(email));
        listResp.EnsureSuccessStatusCode();
        var page = (await listResp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformUserListItemDto>>())!;
        Assert.Single(page.Items);
        Assert.Equal(email, page.Items[0].Email);
    }

    [Fact]
    public async Task Create_with_short_password_returns_400()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            Email: $"ops-{Guid.NewGuid():N}@soma.local",
            FirstName: "Short",
            LastName: "Pwd",
            RoleSlug: "support_agent",
            Password: "too-short"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Create_with_duplicate_email_returns_409()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            Email: PlatformAdminEmail,
            FirstName: "Dup",
            LastName: "Email",
            RoleSlug: "support_agent",
            Password: "long-enough-pwd-1234"));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Deactivate_succeeds_for_non_super_admin_operator()
    {
        using var client = await PlatformAdminClient();

        var email = $"ops-{Guid.NewGuid():N}@soma.local";
        var create = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Bye", "Felicia", "billing_manager", "long-enough-pwd-1234"));
        create.EnsureSuccessStatusCode();
        var created = (await create.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        var del = await client.DeleteAsync($"/platform/users/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);
    }

    [Fact]
    public async Task Deactivate_self_returns_409()
    {
        using var client = await PlatformAdminClient();

        Guid adminId;
        await using (var admin = _pg.CreateAdminContext())
        {
            adminId = (await admin.Database
                .SqlQueryRaw<Guid>("SELECT id FROM platform_users WHERE email = {0}", PlatformAdminEmail)
                .ToListAsync()).First();
        }

        var resp = await client.DeleteAsync($"/platform/users/{adminId}");
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Deactivate_last_super_admin_returns_409()
    {
        using var client = await PlatformAdminClient();

        // Create a second super_admin, then deactivate the seeded one. Should
        // succeed (one super_admin still remains).
        var secondEmail = $"second-super-{Guid.NewGuid():N}@soma.local";
        var create = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            secondEmail, "Second", "Super", "super_admin", "long-enough-pwd-1234"));
        create.EnsureSuccessStatusCode();
        var second = (await create.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        // Now log in as the seeded admin and deactivate the SECOND super_admin —
        // the seeded admin remains, so it should succeed.
        var del = await client.DeleteAsync($"/platform/users/{second.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        // Recreate a second super_admin again and try to deactivate the seeded
        // one logged in as the second (would leave zero supers — should 409).
        var thirdEmail = $"third-super-{Guid.NewGuid():N}@soma.local";
        var thirdPassword = "long-enough-pwd-1234";
        var createThird = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            thirdEmail, "Third", "Super", "super_admin", thirdPassword));
        createThird.EnsureSuccessStatusCode();
        var third = (await createThird.Content.ReadFromJsonAsync<PlatformUserResponseDto>())!;

        // Deactivate the seeded admin while third still exists — should succeed.
        Guid seededId;
        await using (var admin = _pg.CreateAdminContext())
        {
            seededId = (await admin.Database
                .SqlQueryRaw<Guid>("SELECT id FROM platform_users WHERE email = {0}", PlatformAdminEmail)
                .ToListAsync()).First();
        }

        // Log in as the third super_admin (different actor — bypasses self-guard).
        using var thirdClient = _factory.ClientForSubdomain("admin");
        var login = await thirdClient.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(thirdEmail, thirdPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        thirdClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);

        var delSeeded = await thirdClient.DeleteAsync($"/platform/users/{seededId}");
        Assert.Equal(HttpStatusCode.NoContent, delSeeded.StatusCode);

        // Now `third` is the only active super_admin — they can't deactivate themselves.
        var delSelf = await thirdClient.DeleteAsync($"/platform/users/{third.Id}");
        Assert.Equal(HttpStatusCode.Conflict, delSelf.StatusCode);

        // Restore the seeded admin so subsequent tests in this collection keep working.
        await using (var admin = _pg.CreateAdminContext())
        {
            await admin.Database.ExecuteSqlRawAsync(
                "UPDATE platform_users SET deleted_at = NULL, status = {0} WHERE id = {1}",
                (int)UserStatus.Active, seededId);
        }
    }

    [Fact]
    public async Task Create_as_non_super_admin_returns_403()
    {
        using var client = await PlatformAdminClient();

        var supportEmail = $"sup-{Guid.NewGuid():N}@soma.local";
        var supportPassword = "long-enough-pwd-1234";
        var create = await client.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            supportEmail, "Sup", "Port", "support_agent", supportPassword));
        create.EnsureSuccessStatusCode();

        using var supportClient = _factory.ClientForSubdomain("admin");
        var login = await supportClient.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(supportEmail, supportPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        supportClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);

        var attempt = await supportClient.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            $"x-{Guid.NewGuid():N}@soma.local", "X", "Y", "support_agent", "long-enough-pwd-1234"));

        Assert.Equal(HttpStatusCode.Forbidden, attempt.StatusCode);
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
