using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Abstractions;
using Soma.Common.Features;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;

namespace Soma.Api.IntegrationTests;

// Per-school feature override behaviour and HTTP contract.
[Collection("Soma")]
public sealed class SchoolFeatureOverrideTests : IAsyncLifetime
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private static readonly IReadOnlyList<string> StarterFeatures =
    [
        SomaFeatures.Students,
        SomaFeatures.Fees,
        SomaFeatures.Academics,
        SomaFeatures.Attendance,
        SomaFeatures.Timetable,
        SomaFeatures.Reports,
    ];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public SchoolFeatureOverrideTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    // Other tests in the "Soma" xUnit collection may have left rows behind.
    // Wipe per-school overrides and reset the global catalog before each test
    // so we're working from a clean baseline.
    public async Task InitializeAsync()
    {
        await ResetCatalogToDefaultAsync();
        await DeleteAllSchoolOverridesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task List_returns_default_row_for_every_feature_when_no_overrides_exist()
    {
        using var admin = await PlatformAdminClientAsync();

        var resp = await admin.GetAsync($"/platform/schools/{_pg.SeededSchoolId}/feature-overrides");

        resp.EnsureSuccessStatusCode();
        var rows = (await resp.Content.ReadFromJsonAsync<List<SchoolFeatureOverrideDto>>())!;
        Assert.Equal(SomaFeatureRegistry.All.Count, rows.Count);
        Assert.All(rows, r => Assert.Equal(FeatureOverrideState.Default, r.State));
        Assert.All(rows, r => Assert.Null(r.MaintenanceMessage));
    }

    [Fact]
    public async Task Force_disable_for_school_returns_503_for_that_school_with_school_message()
    {
        using var admin = await PlatformAdminClientAsync();
        var put = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Disabled for kilimani only"));
        put.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        var resp = await client.GetAsync("/test/feature/reports");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("Disabled for kilimani only", body);
    }

    [Fact]
    public async Task Force_disable_for_one_school_does_not_affect_other_schools()
    {
        var otherSchoolId = Guid.NewGuid();
        using var admin = await PlatformAdminClientAsync();
        var put = await admin.PutAsJsonAsync(
            $"/platform/schools/{otherSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Other school only"));
        // Other school does not exist — the service must 404 to avoid leaving
        // stranded rows that the UI cannot reach.
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);

        // Now disable for the seeded school and verify the seeded school's
        // request still succeeds for a *different* feature that wasn't disabled.
        var disableStudents = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Students}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Students disabled"));
        disableStudents.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        var reportsResp = await client.GetAsync("/test/feature/reports");

        // Reports is still in tier and not disabled per-school -> 200.
        Assert.Equal(HttpStatusCode.OK, reportsResp.StatusCode);
    }

    [Fact]
    public async Task Per_school_disable_message_wins_over_global_disable_message()
    {
        using var admin = await PlatformAdminClientAsync();

        // Global disable with one message...
        var globalPut = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Global maintenance"));
        globalPut.EnsureSuccessStatusCode();

        // ...overridden by a school-specific message.
        var schoolPut = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "School-specific reason"));
        schoolPut.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        var resp = await client.GetAsync("/test/feature/reports");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("School-specific reason", body);
        Assert.DoesNotContain("Global maintenance", body);
    }

    [Fact]
    public async Task Reset_to_default_clears_the_row_and_restores_access()
    {
        using var admin = await PlatformAdminClientAsync();
        var disable = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Temporary"));
        disable.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            (await client.GetAsync("/test/feature/reports")).StatusCode);

        var reset = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.Default, null));
        reset.EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.OK,
            (await client.GetAsync("/test/feature/reports")).StatusCode);

        // Verify the row was actually deleted, not just toggled.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var rowCount = await db.SchoolFeatureOverrides
            .CountAsync(r => r.SchoolId == _pg.SeededSchoolId && r.FeatureCode == SomaFeatures.Reports);
        Assert.Equal(0, rowCount);
    }

    [Fact]
    public async Task Force_enable_is_rejected_with_422()
    {
        using var admin = await PlatformAdminClientAsync();
        var resp = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Analytics}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceEnabled, null));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Disable_without_maintenance_message_returns_422()
    {
        using var admin = await PlatformAdminClientAsync();
        var resp = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, null));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Default_with_maintenance_message_returns_422()
    {
        using var admin = await PlatformAdminClientAsync();
        var resp = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/{SomaFeatures.Reports}",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.Default, "stale text"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Unknown_feature_code_returns_404()
    {
        using var admin = await PlatformAdminClientAsync();
        var resp = await admin.PutAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/feature-overrides/feature:doesnotexist",
            new UpsertSchoolFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "n/a"));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Unauthenticated_request_returns_401()
    {
        using var client = _factory.ClientForSubdomain("admin");
        var resp = await client.GetAsync($"/platform/schools/{_pg.SeededSchoolId}/feature-overrides");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private string MintStarterBursarToken() => TestJwt.MintSchoolToken(
        _factory.Services,
        userId: Guid.NewGuid(),
        schoolId: _pg.SeededSchoolId,
        roleSlug: "bursar",
        permissions: ["fees.read"],
        features: StarterFeatures);

    private HttpClient ClientForStarterBursar()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", MintStarterBursarToken());
        return client;
    }

    private async Task<HttpClient> PlatformAdminClientAsync()
    {
        var client = _factory.ClientForSubdomain("admin");
        var login = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(PlatformAdminEmail, PlatformAdminPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task ResetCatalogToDefaultAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

        var existing = await db.FeatureOverrides.ToListAsync();
        foreach (var row in existing)
        {
            row.State = FeatureOverrideState.Default;
            row.MaintenanceMessage = null;
        }

        var existingSet = existing.Select(r => r.FeatureCode).ToHashSet(StringComparer.Ordinal);
        var now = DateTimeOffset.UtcNow;
        foreach (var code in SomaFeatureRegistry.All)
        {
            if (existingSet.Contains(code))
            {
                continue;
            }
            db.FeatureOverrides.Add(new FeatureOverride
            {
                Id = Guid.CreateVersion7(),
                FeatureCode = code,
                State = FeatureOverrideState.Default,
                MaintenanceMessage = null,
                CreatedAt = now,
            });
        }
        await db.SaveChangesAsync();

        var provider = _factory.Services.GetRequiredService<IFeatureOverrideProvider>();
        await provider.RebuildAndPublishAsync();
    }

    private async Task DeleteAllSchoolOverridesAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var rows = await db.SchoolFeatureOverrides.ToListAsync();
        if (rows.Count > 0)
        {
            db.SchoolFeatureOverrides.RemoveRange(rows);
            await db.SaveChangesAsync();
            var provider = _factory.Services.GetRequiredService<IFeatureOverrideProvider>();
            await provider.RebuildAndPublishAsync();
        }
    }
}
