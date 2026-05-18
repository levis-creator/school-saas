using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

[Collection("Soma")]
public sealed class FeatureOverrideTests : IAsyncLifetime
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

    public FeatureOverrideTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    // Catalog sync isn't invoked under the Testing environment (Program.cs skips
    // it), and other test classes in the collection may have toggled rows, so
    // we reseed to Default before every test for a deterministic baseline.
    public async Task InitializeAsync() => await ResetCatalogToDefaultAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Feature_in_tier_returns_200_when_no_override()
    {
        using var client = ClientForStarterBursar();

        var resp = await client.GetAsync("/test/feature/reports");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Feature_in_tier_returns_503_when_force_disabled_with_maintenance_message()
    {
        using var admin = await PlatformAdminClientAsync();
        var put = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Reports engine under maintenance"));
        put.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        var resp = await client.GetAsync("/test/feature/reports");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Feature-Status", out var status));
        Assert.Equal("disabled", status!.Single());

        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("feature_unavailable", body);
        Assert.Contains("Reports engine under maintenance", body);
    }

    [Fact]
    public async Task Feature_out_of_tier_returns_402_when_no_override()
    {
        using var client = ClientForStarterBursar();

        var resp = await client.GetAsync("/test/feature/analytics");

        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
    }

    [Fact]
    public async Task Feature_out_of_tier_returns_200_when_force_enabled()
    {
        using var admin = await PlatformAdminClientAsync();
        var put = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Analytics}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceEnabled, null));
        put.EnsureSuccessStatusCode();

        using var client = ClientForStarterBursar();
        var resp = await client.GetAsync("/test/feature/analytics");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Toggle_propagates_to_next_request_without_jwt_refresh()
    {
        using var admin = await PlatformAdminClientAsync();
        using var client = ClientForStarterBursar();

        var initial = await client.GetAsync("/test/feature/reports");
        Assert.Equal(HttpStatusCode.OK, initial.StatusCode);

        var disable = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Hot kill"));
        disable.EnsureSuccessStatusCode();

        // Same client, same JWT — request-time check picks up the kill instantly.
        var killed = await client.GetAsync("/test/feature/reports");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, killed.StatusCode);

        var reset = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.Default, null));
        reset.EnsureSuccessStatusCode();

        var restored = await client.GetAsync("/test/feature/reports");
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
    }

    [Fact]
    public async Task Reset_to_default_clears_stale_maintenance_message()
    {
        using var admin = await PlatformAdminClientAsync();

        await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "Old message"));

        var reset = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.Default, null));
        reset.EnsureSuccessStatusCode();
        var dto = (await reset.Content.ReadFromJsonAsync<FeatureOverrideDto>())!;
        Assert.Equal(FeatureOverrideState.Default, dto.State);
        Assert.Null(dto.MaintenanceMessage);
    }

    [Fact]
    public async Task Update_with_unknown_feature_code_returns_404()
    {
        using var admin = await PlatformAdminClientAsync();

        var resp = await admin.PutAsJsonAsync(
            "/platform/feature-overrides/feature:doesnotexist",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, "n/a"));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Update_force_disabled_without_message_returns_422()
    {
        using var admin = await PlatformAdminClientAsync();

        var resp = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceDisabled, null));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Update_force_enabled_with_message_returns_422()
    {
        using var admin = await PlatformAdminClientAsync();

        var resp = await admin.PutAsJsonAsync(
            $"/platform/feature-overrides/{SomaFeatures.Reports}",
            new UpdateFeatureOverrideDto(FeatureOverrideState.ForceEnabled, "should not be allowed"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task List_returns_all_registered_features()
    {
        using var admin = await PlatformAdminClientAsync();

        var resp = await admin.GetAsync("/platform/feature-overrides");

        resp.EnsureSuccessStatusCode();
        var rows = (await resp.Content.ReadFromJsonAsync<List<FeatureOverrideDto>>())!;
        Assert.Equal(SomaFeatureRegistry.All.Count, rows.Count);
        foreach (var code in SomaFeatureRegistry.All)
        {
            Assert.Contains(rows, r => r.FeatureCode == code);
        }
    }

    [Fact]
    public async Task Requires_features_read_permission()
    {
        using var client = _factory.ClientForSubdomain("admin");
        // No auth header — should not even pass the scheme check.
        var resp = await client.GetAsync("/platform/feature-overrides");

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

    // Ensures every SomaFeatures.* code has a Default row and that the provider
    // cache is wiped, so each test starts from a clean override state.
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
}
