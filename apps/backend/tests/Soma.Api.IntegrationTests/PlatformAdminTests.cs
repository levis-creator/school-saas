using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Auth;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformAdminTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformAdminTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Platform_schools_list_requires_platform_scheme_rejects_school_jwt()
    {
        using var schoolClient = _factory.ClientForSubdomain("kilimani");
        var schoolLogin = await LoginAsync(schoolClient, DevOwnerEmail, DevOwnerPassword);

        using var probe = _factory.ClientForSubdomain("admin");
        probe.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", schoolLogin.AccessToken);

        var resp = await probe.GetAsync("/platform/schools");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Platform_schools_list_returns_seeded_school_for_super_admin()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/schools");

        resp.EnsureSuccessStatusCode();
        var schools = (await resp.Content.ReadFromJsonAsync<List<PlatformSchoolDto>>())!;
        Assert.Contains(schools, s => s.Subdomain == "kilimani");
    }

    [Fact]
    public async Task Platform_stats_returns_counts_for_super_admin()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/stats");

        resp.EnsureSuccessStatusCode();
        var stats = (await resp.Content.ReadFromJsonAsync<PlatformStatsDto>())!;
        Assert.True(stats.TotalSchools >= 1);
        Assert.True(stats.ActiveSchools >= 1);
    }

    [Fact]
    public async Task Suspend_then_reactivate_round_trips_school_status()
    {
        using var client = await PlatformAdminClient();

        var suspend = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/suspend",
            new SuspendSchoolDto("Late payment — test"));
        Assert.Equal(HttpStatusCode.NoContent, suspend.StatusCode);

        await using (var admin = _pg.CreateAdminContext())
        {
            var school = await admin.Schools.FirstAsync(s => s.Id == _pg.SeededSchoolId);
            Assert.Equal(SchoolStatus.Suspended, school.Status);
        }

        var reactivate = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/reactivate",
            new { });
        Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);

        await using (var admin = _pg.CreateAdminContext())
        {
            var school = await admin.Schools.FirstAsync(s => s.Id == _pg.SeededSchoolId);
            Assert.Equal(SchoolStatus.Active, school.Status);
        }
    }

    [Fact]
    public async Task Suspend_with_blank_reason_returns_400()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/suspend",
            new SuspendSchoolDto(""));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Impersonation_token_carries_impersonated_by_claim_and_audits_event()
    {
        using var platform = await PlatformAdminClient();

        Guid ownerUserId;
        Guid platformUserId;
        await using (var admin = _pg.CreateAdminContext())
        {
            ownerUserId = await admin.Users
                .Where(u => u.Email == DevOwnerEmail)
                .Select(u => u.Id).FirstAsync();
            platformUserId = (await admin.Database
                .SqlQueryRaw<Guid>("SELECT id FROM platform_users WHERE email = {0}", PlatformAdminEmail)
                .ToListAsync()).First();
        }

        var resp = await platform.PostAsJsonAsync(
            "/platform/impersonate/start",
            new StartImpersonationDto(_pg.SeededSchoolId, ownerUserId, "Help debug missing receipt"));

        resp.EnsureSuccessStatusCode();
        var token = (await resp.Content.ReadFromJsonAsync<ImpersonationTokenDto>())!;
        Assert.False(string.IsNullOrWhiteSpace(token.AccessToken));
        Assert.True(token.ExpiresAt > DateTimeOffset.UtcNow);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.AccessToken);
        var impersonatedBy = jwt.Claims.FirstOrDefault(c => c.Type == SomaJwtClaims.ImpersonatedBy);
        Assert.NotNull(impersonatedBy);
        Assert.Equal(platformUserId.ToString(), impersonatedBy!.Value);

        var sub = jwt.Claims.FirstOrDefault(c => c.Type == SomaJwtClaims.Sub);
        Assert.Equal(ownerUserId.ToString(), sub!.Value);

        await using var adminDb = _pg.CreateAdminContext();
        var auditEntry = await adminDb.AuditLogs.IgnoreQueryFilters()
            .Where(a => a.SchoolId == _pg.SeededSchoolId
                && a.Code == "impersonation.started"
                && a.EntityType == "Impersonation")
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();
        Assert.NotNull(auditEntry);
        Assert.Equal(platformUserId, auditEntry!.UserId);
        Assert.Equal(AuditAction.BusinessEvent, auditEntry.Action);
    }

    [Fact]
    public async Task Impersonation_requires_reason()
    {
        using var platform = await PlatformAdminClient();
        Guid ownerUserId;
        await using (var admin = _pg.CreateAdminContext())
        {
            ownerUserId = await admin.Users
                .Where(u => u.Email == DevOwnerEmail)
                .Select(u => u.Id).FirstAsync();
        }

        var resp = await platform.PostAsJsonAsync(
            "/platform/impersonate/start",
            new StartImpersonationDto(_pg.SeededSchoolId, ownerUserId, ""));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Impersonation_rejected_when_school_inactive()
    {
        using var platform = await PlatformAdminClient();
        Guid ownerUserId;
        await using (var admin = _pg.CreateAdminContext())
        {
            ownerUserId = await admin.Users
                .Where(u => u.Email == DevOwnerEmail)
                .Select(u => u.Id).FirstAsync();

            var school = await admin.Schools.FirstAsync(s => s.Id == _pg.SeededSchoolId);
            school.Status = SchoolStatus.Suspended;
            await admin.SaveChangesAsync();
        }

        try
        {
            var resp = await platform.PostAsJsonAsync(
                "/platform/impersonate/start",
                new StartImpersonationDto(_pg.SeededSchoolId, ownerUserId, "blocked"));

            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        }
        finally
        {
            await using var admin = _pg.CreateAdminContext();
            var school = await admin.Schools.FirstAsync(s => s.Id == _pg.SeededSchoolId);
            school.Status = SchoolStatus.Active;
            await admin.SaveChangesAsync();
        }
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

    private static async Task<LoginResponseDto> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoginResponseDto>())!;
    }
}
