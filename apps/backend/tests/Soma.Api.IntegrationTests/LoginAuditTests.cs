using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class LoginAuditTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public LoginAuditTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Successful_login_writes_a_login_success_audit_row()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var row = await FindLatestLoginRowAsync(marker);
        Assert.NotNull(row);
        Assert.Equal("login.success", row!.Code);
        Assert.Equal(DevOwnerEmail, row.ActorEmail);
        Assert.NotNull(row.UserId);
        // AfterJson captures forensic context (ip + user_agent). Don't assert
        // exact contents — test HTTP client doesn't pass a real UA — but the
        // JSON object should at least exist.
        Assert.False(string.IsNullOrEmpty(row.AfterJson));
    }

    [Fact]
    public async Task Failed_login_with_wrong_password_writes_login_failed_row()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, "definitely-wrong-password"));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var row = await FindLatestLoginRowAsync(marker);
        Assert.NotNull(row);
        Assert.Equal("login.failed", row!.Code);
        // The attempted email survives so brute-force sweeps are auditable.
        Assert.Equal(DevOwnerEmail, row.ActorEmail);
    }

    [Fact]
    public async Task Failed_login_for_unknown_email_uses_the_same_code_so_existence_is_not_leaked()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);
        var attemptedEmail = $"ghost-{Guid.NewGuid():N}@example.test";

        var resp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(attemptedEmail, "doesnt-matter"));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var row = await FindLatestLoginRowAsync(marker);
        Assert.NotNull(row);
        // Critical: code MUST be the same as "wrong password" — otherwise an
        // attacker tailing the audit stream could enumerate valid emails.
        Assert.Equal("login.failed", row!.Code);
        // UserId is null because the email didn't resolve to a real user. The
        // attempted email is still recorded for forensic visibility.
        Assert.Null(row.UserId);
        Assert.Equal(attemptedEmail, row.ActorEmail);
    }

    [Fact]
    public async Task Successful_platform_login_writes_audit_row_with_null_school_id()
    {
        using var client = _factory.ClientForSubdomain("admin");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);

        var resp = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto("admin@soma.local", "change-me-in-prod"));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var row = await FindLatestPlatformLoginRowAsync(marker);
        Assert.NotNull(row);
        Assert.Equal("login.success", row!.Code);
        // SchoolId is NULL for platform events — no tenant owns them.
        Assert.Null(row.SchoolId);
        Assert.Equal("admin@soma.local", row.ActorEmail);
        Assert.NotNull(row.UserId);
        Assert.Equal("super_admin", row.ActorRole);
        Assert.False(string.IsNullOrEmpty(row.AfterJson));
    }

    [Fact]
    public async Task Failed_platform_login_with_wrong_password_writes_login_failed_row()
    {
        using var client = _factory.ClientForSubdomain("admin");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);

        var resp = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto("admin@soma.local", "definitely-wrong-password"));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var row = await FindLatestPlatformLoginRowAsync(marker);
        Assert.NotNull(row);
        Assert.Equal("login.failed", row!.Code);
        Assert.Null(row.SchoolId);
        Assert.Equal("admin@soma.local", row.ActorEmail);
    }

    [Fact]
    public async Task Failed_platform_login_for_unknown_email_uses_same_code_so_existence_is_not_leaked()
    {
        using var client = _factory.ClientForSubdomain("admin");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);
        var attempted = $"ghost-{Guid.NewGuid():N}@soma.local";

        var resp = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(attempted, "doesnt-matter"));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        var row = await FindLatestPlatformLoginRowAsync(marker);
        Assert.NotNull(row);
        Assert.Equal("login.failed", row!.Code);
        Assert.Null(row.SchoolId);
        Assert.Null(row.UserId);
        Assert.Equal(attempted, row.ActorEmail);
    }

    [Fact]
    public async Task Tenant_audit_reader_does_not_surface_platform_scope_rows()
    {
        // Force a platform-scope row to exist so the assertion is meaningful.
        using var platformClient = _factory.ClientForSubdomain("admin");
        var marker = DateTimeOffset.UtcNow.AddSeconds(-1);
        var platformLoginResp = await platformClient.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto("admin@soma.local", "change-me-in-prod"));
        platformLoginResp.EnsureSuccessStatusCode();
        Assert.NotNull(await FindLatestPlatformLoginRowAsync(marker));

        // Query via the soma_app (RLS-subject) connection scoped to the seeded
        // school. RLS policy is `school_id::text = current_setting(...)`,
        // which yields false for NULL — platform rows must be invisible at
        // the DB level (the production path), not just at the service layer.
        await using var tenant = _pg.CreateAppContextFor(_pg.SeededSchoolId);
        var visibleEmails = await tenant.AuditLogs
            .Where(a => a.CreatedAt >= marker)
            .Select(a => a.ActorEmail)
            .ToListAsync();

        Assert.DoesNotContain("admin@soma.local", visibleEmails);
    }

    private async Task<AuditLog?> FindLatestLoginRowAsync(DateTimeOffset since)
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.SchoolId == _pg.SeededSchoolId
                && (a.Code == "login.success" || a.Code == "login.failed")
                && a.CreatedAt >= since)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();
    }

    private async Task<AuditLog?> FindLatestPlatformLoginRowAsync(DateTimeOffset since)
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.SchoolId == null
                && (a.Code == "login.success" || a.Code == "login.failed")
                && a.CreatedAt >= since)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();
    }
}
