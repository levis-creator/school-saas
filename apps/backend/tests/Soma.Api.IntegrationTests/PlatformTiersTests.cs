using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.PlatformUsers;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformTiersTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformTiersTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task List_returns_seeded_tiers_for_super_admin()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/tiers");

        resp.EnsureSuccessStatusCode();
        var tiers = (await resp.Content.ReadFromJsonAsync<List<PlatformTierDto>>())!;
        Assert.Contains(tiers, t => t.Slug == "starter");
        Assert.Contains(tiers, t => t.Slug == "growth");
        Assert.Contains(tiers, t => t.Slug == "pro");
    }

    [Fact]
    public async Task Create_then_get_round_trips()
    {
        using var client = await PlatformAdminClient();
        var slug = $"test-{Guid.NewGuid():N}".Substring(0, 20);

        try
        {
            var create = await client.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
                Slug: slug,
                Name: "Test Plan",
                MonthlyPriceKes: 7500m,
                Features: ["Feature one", "Feature two"],
                SortOrder: 99,
                IsActive: true,
                MaxStudents: 500,
                MaxStaff: 50));
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var created = (await create.Content.ReadFromJsonAsync<PlatformTierDto>())!;
            Assert.Equal(slug, created.Slug);
            Assert.Equal(7500m, created.MonthlyPriceKes);

            var get = await client.GetAsync($"/platform/tiers/{created.Id}");
            get.EnsureSuccessStatusCode();
            var fetched = (await get.Content.ReadFromJsonAsync<PlatformTierDto>())!;
            Assert.Equal("Test Plan", fetched.Name);
            Assert.Equal(2, fetched.Features.Count);
            Assert.Equal(500, fetched.MaxStudents);
            Assert.Equal(50, fetched.MaxStaff);
        }
        finally
        {
            await DeleteBySlug(slug);
        }
    }

    [Fact]
    public async Task Create_with_duplicate_slug_returns_4xx()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
            Slug: "starter",  // already seeded
            Name: "Duplicate",
            MonthlyPriceKes: 1m,
            Features: [],
            SortOrder: 0,
            IsActive: true,
            MaxStudents: null,
            MaxStaff: null));

        // ConflictException → DomainException → 4xx via ExceptionHandlingMiddleware.
        Assert.True((int)resp.StatusCode >= 400 && (int)resp.StatusCode < 500,
            $"expected 4xx, got {(int)resp.StatusCode}");
    }

    [Fact]
    public async Task Create_with_invalid_slug_returns_400()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
            Slug: "INVALID UPPER",
            Name: "Bad",
            MonthlyPriceKes: 1m,
            Features: [],
            SortOrder: 0,
            IsActive: true,
            MaxStudents: null,
            MaxStaff: null));

        // ValidationFilter rejects body-shape failures with 422 by default.
        Assert.True(resp.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity,
            $"expected validation failure, got {(int)resp.StatusCode}");
    }

    [Fact]
    public async Task Update_mutates_name_price_features_and_sort_order()
    {
        using var client = await PlatformAdminClient();
        var slug = $"upd-{Guid.NewGuid():N}".Substring(0, 20);

        try
        {
            var created = (await (await client.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
                slug, "Initial", 1000m, ["Old feat"], 50, true, MaxStudents: 100, MaxStaff: 10)))
                .Content.ReadFromJsonAsync<PlatformTierDto>())!;

            var update = await client.PutAsJsonAsync($"/platform/tiers/{created.Id}", new UpdateTierDto(
                Name: "Revised",
                MonthlyPriceKes: 1500m,
                Features: ["New feat 1", "New feat 2"],
                SortOrder: 60,
                MaxStudents: 250,
                MaxStaff: null));
            update.EnsureSuccessStatusCode();

            var updated = (await update.Content.ReadFromJsonAsync<PlatformTierDto>())!;
            Assert.Equal("Revised", updated.Name);
            Assert.Equal(1500m, updated.MonthlyPriceKes);
            Assert.Equal(60, updated.SortOrder);
            Assert.Equal(2, updated.Features.Count);
            Assert.Equal(250, updated.MaxStudents);
            Assert.Null(updated.MaxStaff);
            // Slug is immutable post-create.
            Assert.Equal(slug, updated.Slug);
        }
        finally
        {
            await DeleteBySlug(slug);
        }
    }

    [Fact]
    public async Task Deactivate_hides_tier_from_active_only_list_then_activate_restores_it()
    {
        using var client = await PlatformAdminClient();
        var slug = $"de-{Guid.NewGuid():N}".Substring(0, 20);

        try
        {
            var created = (await (await client.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
                slug, "Cycle", 100m, [], 90, true, MaxStudents: null, MaxStaff: null)))
                .Content.ReadFromJsonAsync<PlatformTierDto>())!;

            var deactivate = await client.PostAsJsonAsync($"/platform/tiers/{created.Id}/deactivate", new { });
            deactivate.EnsureSuccessStatusCode();
            Assert.False((await deactivate.Content.ReadFromJsonAsync<PlatformTierDto>())!.IsActive);

            // Active-only list should not surface the deactivated row.
            var activeOnly = (await (await client.GetAsync("/platform/tiers?includeInactive=false"))
                .Content.ReadFromJsonAsync<List<PlatformTierDto>>())!;
            Assert.DoesNotContain(activeOnly, t => t.Slug == slug);

            // Full list still surfaces it.
            var full = (await (await client.GetAsync("/platform/tiers?includeInactive=true"))
                .Content.ReadFromJsonAsync<List<PlatformTierDto>>())!;
            Assert.Contains(full, t => t.Slug == slug && !t.IsActive);

            var activate = await client.PostAsJsonAsync($"/platform/tiers/{created.Id}/activate", new { });
            activate.EnsureSuccessStatusCode();
            Assert.True((await activate.Content.ReadFromJsonAsync<PlatformTierDto>())!.IsActive);
        }
        finally
        {
            await DeleteBySlug(slug);
        }
    }

    [Fact]
    public async Task FeatureCatalog_returns_humanised_entries_for_every_registered_code()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.GetAsync("/platform/tiers/feature-catalog");

        resp.EnsureSuccessStatusCode();
        var catalog = (await resp.Content.ReadFromJsonAsync<List<FeatureCatalogEntryDto>>())!;
        // Sanity: every entry has both a code and a label, no blanks.
        Assert.NotEmpty(catalog);
        Assert.All(catalog, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Code));
            Assert.False(string.IsNullOrWhiteSpace(e.Label));
        });
        // Concrete check that the humaniser produces an expected label.
        Assert.Contains(catalog, e => e.Code == "feature:bulk_sms" && e.Label == "Bulk SMS");
        Assert.Contains(catalog, e => e.Code == "feature:students" && e.Label == "Students");
    }

    [Fact]
    public async Task SupportAgent_can_read_tiers_but_cannot_write()
    {
        // support_agent default perms include tiers.read but NOT tiers.write.
        using var operatorClient = await SupportAgentClient();

        var list = await operatorClient.GetAsync("/platform/tiers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var createAttempt = await operatorClient.PostAsJsonAsync("/platform/tiers", new CreateTierDto(
            Slug: $"x-{Guid.NewGuid():N}".Substring(0, 20),
            Name: "Forbidden",
            MonthlyPriceKes: 1m,
            MaxStudents: null,
            MaxStaff: null,
            Features: [],
            SortOrder: 0,
            IsActive: true));
        Assert.Equal(HttpStatusCode.Forbidden, createAttempt.StatusCode);
    }

    private async Task DeleteBySlug(string slug)
    {
        // No hard-delete endpoint by design. Strip the row directly via the
        // admin DB context so a failing test does not leak a tier into the
        // seeded catalog and break ordering assertions elsewhere.
        await using var admin = _pg.CreateAdminContext();
        var row = admin.Set<Soma.Modules.Identity.Entities.SubscriptionTier>()
            .FirstOrDefault(t => t.Slug == slug);
        if (row is not null)
        {
            admin.Remove(row);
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

    private async Task<HttpClient> SupportAgentClient()
    {
        using var admin = await PlatformAdminClient();
        var email = $"sup-{Guid.NewGuid():N}@soma.local";
        var password = "long-enough-pwd-1234";
        var create = await admin.PostAsJsonAsync("/platform/users", new CreatePlatformUserDto(
            email, "Sup", "Port", "support_agent", password));
        create.EnsureSuccessStatusCode();

        var client = _factory.ClientForSubdomain("admin");
        var login = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(email, password));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }
}
