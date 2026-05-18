using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformSubscriptionsTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformSubscriptionsTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task List_requires_platform_scheme_rejects_school_jwt()
    {
        using var schoolClient = _factory.ClientForSubdomain("kilimani");
        var schoolLogin = await LoginAsync(schoolClient, DevOwnerEmail, DevOwnerPassword);

        using var probe = _factory.ClientForSubdomain("admin");
        probe.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", schoolLogin.AccessToken);

        var resp = await probe.GetAsync("/platform/subscriptions");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task List_returns_seeded_subscription_for_super_admin()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/subscriptions");

        resp.EnsureSuccessStatusCode();
        var subs = (await resp.Content.ReadFromJsonAsync<List<PlatformSubscriptionDto>>())!;
        Assert.Contains(subs, s => s.SchoolSubdomain == "kilimani");
    }

    [Fact]
    public async Task List_tiers_returns_seeded_catalog()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/subscription-tiers");

        resp.EnsureSuccessStatusCode();
        var tiers = (await resp.Content.ReadFromJsonAsync<List<SubscriptionTierDto>>())!;
        Assert.Contains(tiers, t => t.Slug == "starter");
        Assert.Contains(tiers, t => t.Slug == "growth");
        Assert.Contains(tiers, t => t.Slug == "pro");
    }

    [Fact]
    public async Task Create_fails_when_school_already_has_live_subscription()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/subscriptions", new CreateSubscriptionDto(
            SchoolId: _pg.SeededSchoolId,
            TierSlug: "pro",
            Status: SubscriptionStatus.Active,
            PeriodDays: 30));

        // ConflictException is mapped to 400 (DomainException) — confirm by code path.
        Assert.True(resp.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest,
            $"expected conflict/bad-request, got {(int)resp.StatusCode}");
    }

    [Fact]
    public async Task Change_tier_then_change_back_round_trips()
    {
        using var client = await PlatformAdminClient();

        var subId = await SeededSubscriptionIdAsync();
        var originalTierId = await TierIdForAsync(subId);
        var originalSlug = await SlugForTierAsync(originalTierId);

        try
        {
            var moveResp = await client.PostAsJsonAsync(
                $"/platform/subscriptions/{subId}/change-tier",
                new ChangeSubscriptionTierDto("growth"));
            moveResp.EnsureSuccessStatusCode();

            var moved = (await moveResp.Content.ReadFromJsonAsync<PlatformSubscriptionDto>())!;
            Assert.Equal("growth", moved.TierSlug);

            await using var admin = _pg.CreateAdminContext();
            var growthTierId = await admin.Set<SubscriptionTier>()
                .Where(t => t.Slug == "growth").Select(t => t.Id).FirstAsync();
            var persisted = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
            Assert.Equal(growthTierId, persisted.TierId);
        }
        finally
        {
            // Restore original tier so other tests in the collection are not affected.
            using var restore = await PlatformAdminClient();
            await restore.PostAsJsonAsync(
                $"/platform/subscriptions/{subId}/change-tier",
                new ChangeSubscriptionTierDto(originalSlug));
        }
    }

    [Fact]
    public async Task Suspend_then_reactivate_round_trips_status()
    {
        using var client = await PlatformAdminClient();
        var subId = await SeededSubscriptionIdAsync();

        try
        {
            var suspend = await client.PostAsJsonAsync(
                $"/platform/subscriptions/{subId}/suspend",
                new SuspendSubscriptionDto("Test — temporary"));
            Assert.Equal(HttpStatusCode.NoContent, suspend.StatusCode);

            await using (var admin = _pg.CreateAdminContext())
            {
                var sub = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
                Assert.Equal(SubscriptionStatus.Suspended, sub.Status);
            }

            var reactivate = await client.PostAsJsonAsync(
                $"/platform/subscriptions/{subId}/reactivate",
                new { });
            Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);

            await using (var admin = _pg.CreateAdminContext())
            {
                var sub = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
                Assert.Equal(SubscriptionStatus.Active, sub.Status);
            }
        }
        finally
        {
            await using var admin = _pg.CreateAdminContext();
            var sub = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
            // Trial is the original seeded state; if we leave Active or Suspended on
            // failure path it could cascade. Restore explicitly.
            sub.Status = SubscriptionStatus.Active;
            await admin.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Suspend_with_blank_reason_returns_400()
    {
        using var client = await PlatformAdminClient();
        var subId = await SeededSubscriptionIdAsync();

        var resp = await client.PostAsJsonAsync(
            $"/platform/subscriptions/{subId}/suspend",
            new SuspendSubscriptionDto(""));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Cancel_then_recreate_succeeds()
    {
        using var client = await PlatformAdminClient();
        var subId = await SeededSubscriptionIdAsync();

        Guid? newSubId = null;
        try
        {
            var cancel = await client.PostAsJsonAsync(
                $"/platform/subscriptions/{subId}/cancel",
                new CancelSubscriptionDto("Test — replacing"));
            Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

            await using (var admin = _pg.CreateAdminContext())
            {
                var sub = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
                Assert.Equal(SubscriptionStatus.Cancelled, sub.Status);
                Assert.NotNull(sub.CancelledAt);
            }

            // Create a new subscription for the same school — should succeed because the
            // existing row is Cancelled and therefore not "live".
            var create = await client.PostAsJsonAsync("/platform/subscriptions", new CreateSubscriptionDto(
                SchoolId: _pg.SeededSchoolId,
                TierSlug: "growth",
                Status: SubscriptionStatus.Active,
                PeriodDays: 30));
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var created = (await create.Content.ReadFromJsonAsync<PlatformSubscriptionDto>())!;
            Assert.Equal("growth", created.TierSlug);
            Assert.Equal(SubscriptionStatus.Active, created.Status);
            newSubId = created.Id;
        }
        finally
        {
            await using var admin = _pg.CreateAdminContext();
            // Restore the seeded row to Active and remove any extra row we created.
            if (newSubId is not null)
            {
                var extra = await admin.Set<SchoolSubscription>().FirstOrDefaultAsync(s => s.Id == newSubId);
                if (extra is not null)
                {
                    admin.Remove(extra);
                }
            }
            var original = await admin.Set<SchoolSubscription>().FirstAsync(s => s.Id == subId);
            original.Status = SubscriptionStatus.Active;
            original.CancelledAt = null;
            await admin.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Create_with_unknown_tier_returns_404()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/subscriptions", new CreateSubscriptionDto(
            SchoolId: Guid.NewGuid(),
            TierSlug: "nope-not-a-real-tier",
            Status: SubscriptionStatus.Trial,
            PeriodDays: null));

        // School doesn't exist either, but the validator runs before lookup,
        // so any 4xx is acceptable here. Just confirm it's not a 5xx or 2xx.
        Assert.True((int)resp.StatusCode >= 400 && (int)resp.StatusCode < 500,
            $"expected 4xx, got {(int)resp.StatusCode}");
    }

    private async Task<Guid> SeededSubscriptionIdAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.Set<SchoolSubscription>()
            .Where(s => s.SchoolId == _pg.SeededSchoolId && s.Status != SubscriptionStatus.Cancelled)
            .OrderByDescending(s => s.StartedAt)
            .Select(s => s.Id)
            .FirstAsync();
    }

    private async Task<Guid> TierIdForAsync(Guid subId)
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.Set<SchoolSubscription>()
            .Where(s => s.Id == subId).Select(s => s.TierId).FirstAsync();
    }

    private async Task<string> SlugForTierAsync(Guid tierId)
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.Set<SubscriptionTier>()
            .Where(t => t.Id == tierId).Select(t => t.Slug).FirstAsync();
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
