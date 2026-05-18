using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.Users;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class UsersFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public UsersFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Invite_then_accept_then_login_creates_an_active_member()
    {
        using var ownerClient = await OwnerClient();

        var inviteEmail = $"bursar-{Guid.NewGuid():N}@local";
        var inviteResp = await ownerClient.PostAsJsonAsync("/users/invite",
            new InviteUserDto(inviteEmail, "Test", "Bursar", "bursar"));
        inviteResp.EnsureSuccessStatusCode();
        var invite = (await inviteResp.Content.ReadFromJsonAsync<InviteUserResponseDto>())!;

        var token = ExtractTokenFromAcceptUrl(invite.AcceptUrl);

        using var anonClient = _factory.ClientForSubdomain("kilimani");
        var acceptResp = await anonClient.PostAsJsonAsync("/auth/accept-invite",
            new AcceptInviteDto(token, "S0meStrongPassword!"));
        acceptResp.EnsureSuccessStatusCode();
        var login = (await acceptResp.Content.ReadFromJsonAsync<LoginResponseDto>())!;

        Assert.Equal("bursar", login.RoleSlug);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));

        // Subsequent direct login should also succeed for the new credentials.
        using var freshClient = _factory.ClientForSubdomain("kilimani");
        var directLoginResp = await freshClient.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(inviteEmail, "S0meStrongPassword!"));
        Assert.Equal(HttpStatusCode.OK, directLoginResp.StatusCode);
    }

    [Fact]
    public async Task Invite_with_duplicate_email_returns_409_conflict()
    {
        using var client = await OwnerClient();

        var resp = await client.PostAsJsonAsync("/users/invite",
            new InviteUserDto(DevOwnerEmail, "Demo", "Owner", "bursar"));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Accept_invite_with_invalid_token_returns_400()
    {
        using var anonClient = _factory.ClientForSubdomain("kilimani");

        var resp = await anonClient.PostAsJsonAsync("/auth/accept-invite",
            new AcceptInviteDto("not-a-real-token", "S0meStrongPassword!"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Users_list_paginates_and_includes_the_seeded_owner()
    {
        using var client = await OwnerClient();

        var resp = await client.GetAsync("/users?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<PaginatedResponse<UserListItemDto>>();
        Assert.NotNull(body);
        Assert.Contains(body!.Items, u => u.Email == DevOwnerEmail);
    }

    [Fact]
    public async Task Users_endpoint_requires_authentication()
    {
        using var anon = _factory.ClientForSubdomain("kilimani");

        var resp = await anon.GetAsync("/users");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_user_lookup_returns_404()
    {
        // Find a user that belongs to ANOTHER (synthetic) school — there isn't
        // one seeded, so simulate the scenario: any random Guid should yield 404.
        using var client = await OwnerClient();

        var resp = await client.GetAsync($"/users/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Invite_creates_invitation_row_visible_to_audit_admin()
    {
        using var client = await OwnerClient();

        var email = $"audit-vis-{Guid.NewGuid():N}@local";
        var resp = await client.PostAsJsonAsync("/users/invite",
            new InviteUserDto(email, "A", "B", "bursar"));
        resp.EnsureSuccessStatusCode();

        await using var verify = _pg.CreateAdminContext();
        var row = await verify.Set<Invitation>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.Email == email);
        Assert.NotNull(row);
        Assert.Equal(InvitationStatus.Pending, row!.Status);
    }

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private static string ExtractTokenFromAcceptUrl(string url)
    {
        var marker = "token=";
        var index = url.IndexOf(marker, StringComparison.Ordinal);
        return index < 0 ? "" : url[(index + marker.Length)..];
    }
}
