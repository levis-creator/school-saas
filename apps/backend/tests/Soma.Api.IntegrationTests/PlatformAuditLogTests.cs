using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformAuditLogTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformAuditLogTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task List_returns_paginated_audit_log_with_school_enrichment()
    {
        using var client = await PlatformAdminClient();

        // Trigger an audit-worthy event so the log has something to show.
        var suspend = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/suspend",
            new SuspendSchoolDto("Audit-log test"));
        suspend.EnsureSuccessStatusCode();

        try
        {
            var resp = await client.GetAsync("/platform/audit-log?page=1&pageSize=10");
            resp.EnsureSuccessStatusCode();

            var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformAuditLogListItemDto>>())!;
            Assert.NotEmpty(page.Items);
            // School-scope rows must have a subdomain; platform-scope rows (the
            // login.success/failed events introduced with platform-login audit)
            // legitimately have a null SchoolId AND null Subdomain. Assert
            // the *correlation* — never the absolute non-null shape.
            Assert.All(page.Items, i =>
            {
                if (i.SchoolId is not null)
                {
                    Assert.False(string.IsNullOrEmpty(i.SchoolSubdomain));
                }
                else
                {
                    Assert.Null(i.SchoolSubdomain);
                }
            });
        }
        finally
        {
            // Restore the school's status even if assertions fail — otherwise
            // every subsequent test in the collection that uses the kilimani
            // subdomain gets a 404 from the tenant resolver.
            var reactivate = await client.PostAsJsonAsync(
                $"/platform/schools/{_pg.SeededSchoolId}/reactivate", new { });
            reactivate.EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task List_filter_by_school_returns_only_that_tenant()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync(
            $"/platform/audit-log?schoolId={_pg.SeededSchoolId}&page=1&pageSize=50");
        resp.EnsureSuccessStatusCode();

        var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformAuditLogListItemDto>>())!;
        Assert.All(page.Items, i => Assert.Equal(_pg.SeededSchoolId, i.SchoolId));
    }

    [Fact]
    public async Task List_filter_by_action_works()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync($"/platform/audit-log?action={(int)AuditAction.BusinessEvent}&page=1&pageSize=50");
        resp.EnsureSuccessStatusCode();

        var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformAuditLogListItemDto>>())!;
        Assert.All(page.Items, i => Assert.Equal(AuditAction.BusinessEvent, i.Action));
    }

    [Fact]
    public async Task Get_returns_detail_with_before_and_after_json_when_present()
    {
        using var client = await PlatformAdminClient();

        // Seed a school-scope row directly. Platform-side actions like school
        // suspend don't currently generate audit rows (the AuditLogInterceptor
        // short-circuits when no tenant is in scope), so the test can't rely
        // on producing one through the API surface alone.
        var sampleId = Guid.CreateVersion7();
        await using (var admin = _pg.CreateAdminContext())
        {
            admin.AuditLogs.Add(new AuditLog
            {
                Id = sampleId,
                SchoolId = _pg.SeededSchoolId,
                UserId = null,
                ActorEmail = "test@kilimani.local",
                ActorRole = "school_owner",
                Action = AuditAction.BusinessEvent,
                EntityType = "School",
                EntityId = _pg.SeededSchoolId.ToString(),
                Code = "test.seed",
                BeforeJson = "{\"status\":\"Active\"}",
                AfterJson = "{\"status\":\"Suspended\"}",
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await admin.SaveChangesAsync();
        }

        var resp = await client.GetAsync($"/platform/audit-log/{sampleId}");
        resp.EnsureSuccessStatusCode();

        var detail = (await resp.Content.ReadFromJsonAsync<PlatformAuditLogDetailDto>())!;
        Assert.Equal(sampleId, detail.Id);
        Assert.False(string.IsNullOrEmpty(detail.SchoolSubdomain));
        Assert.False(string.IsNullOrEmpty(detail.BeforeJson));
        Assert.False(string.IsNullOrEmpty(detail.AfterJson));
    }

    [Fact]
    public async Task Audit_row_captures_actor_email_and_role_at_write_time()
    {
        using var client = await PlatformAdminClient();

        // Trigger an audit-worthy event so we know there's a recent row.
        var suspend = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/suspend",
            new SuspendSchoolDto("Actor-snapshot test"));
        suspend.EnsureSuccessStatusCode();

        try
        {
            // Read the latest audit row directly to assert the snapshot landed,
            // independent of the enrichment query in PlatformAuditService.
            await using var admin = _pg.CreateAdminContext();
            var latest = await admin.AuditLogs
                .IgnoreQueryFilters()
                .OrderByDescending(a => a.CreatedAt)
                .FirstAsync();

            Assert.False(string.IsNullOrEmpty(latest.ActorEmail));
            Assert.Equal(PlatformAdminEmail, latest.ActorEmail);
            Assert.Equal("super_admin", latest.ActorRole);
        }
        finally
        {
            var reactivate = await client.PostAsJsonAsync(
                $"/platform/schools/{_pg.SeededSchoolId}/reactivate", new { });
            reactivate.EnsureSuccessStatusCode();
        }
    }

    [Fact]
    public async Task Get_unknown_id_returns_404()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync($"/platform/audit-log/{Guid.NewGuid()}");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, resp.StatusCode);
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
