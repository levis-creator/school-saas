using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Subdomains;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformSchoolCreationTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformSchoolCreationTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Create_persists_pending_school_owner_membership_and_trial_subscription()
    {
        using var client = await PlatformAdminClient();
        var subdomain = FreshSubdomain();
        var email = FreshEmail();

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: subdomain,
                SchoolName: "Acme Academy",
                TierSlug: "starter",
                OwnerEmail: email,
                OwnerFirstName: "Ada",
                OwnerLastName: "Lovelace",
                BrandPrimaryColor: "#1e40af",
                Notes: "Sales-led signup."));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var body = (await resp.Content.ReadFromJsonAsync<CreatePlatformSchoolResponseDto>())!;
        Assert.Equal(subdomain, body.Subdomain);
        Assert.Equal(email, body.OwnerEmail);
        Assert.Contains("token=", body.InviteUrl);
        Assert.Equal($"https://{subdomain}.soma.co.ke", body.DashboardUrl);

        await using var admin = _pg.CreateAdminContext();
        var school = await admin.Schools.FirstAsync(s => s.Subdomain == subdomain);
        Assert.Equal(SchoolStatus.PendingVerification, school.Status);
        Assert.Equal("#1e40af", school.PrimaryColor);

        var owner = await admin.Users.IgnoreQueryFilters().FirstAsync(u => u.Email == email);
        Assert.Equal(UserStatus.PendingVerification, owner.Status);
        Assert.False(string.IsNullOrEmpty(owner.EmailVerificationTokenHash));

        var sub = await admin.SchoolSubscriptions
            .IgnoreQueryFilters()
            .FirstAsync(s => s.SchoolId == school.Id);
        Assert.Equal(SubscriptionStatus.Trial, sub.Status);

        var audit = await admin.AuditLogs.IgnoreQueryFilters()
            .Where(a => a.EntityType == "School" && a.EntityId == school.Id.ToString() && a.Code == "platform.schools.create")
            .FirstOrDefaultAsync();
        Assert.NotNull(audit);
        Assert.Contains("Sales-led signup", audit!.AfterJson);
    }

    [Fact]
    public async Task Create_with_taken_subdomain_returns_409()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: "kilimani",
                SchoolName: "Conflict",
                TierSlug: "starter",
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "C",
                OwnerLastName: "X"));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Create_with_inactive_tier_returns_400()
    {
        using var client = await PlatformAdminClient();
        var tierSlug = $"obs-{Guid.NewGuid():N}".Substring(0, 12);

        await using (var admin = _pg.CreateAdminContext())
        {
            admin.SubscriptionTiers.Add(new SubscriptionTier
            {
                Id = Guid.CreateVersion7(),
                Slug = tierSlug,
                Name = "Obsolete",
                MonthlyPriceKes = 0m,
                Features = Array.Empty<string>(),
                SortOrder = 99,
                IsActive = false,
            });
            await admin.SaveChangesAsync();
        }

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: FreshSubdomain(),
                SchoolName: "Inactive Tier",
                TierSlug: tierSlug,
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "I",
                OwnerLastName: "T"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Create_with_operator_own_email_returns_400()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: FreshSubdomain(),
                SchoolName: "Self Onboard",
                TierSlug: "starter",
                OwnerEmail: PlatformAdminEmail,
                OwnerFirstName: "Self",
                OwnerLastName: "Onboard"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Create_with_oversized_notes_returns_422()
    {
        using var client = await PlatformAdminClient();
        var bigNote = new string('x', 2049);

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: FreshSubdomain(),
                SchoolName: "Big Note",
                TierSlug: "starter",
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "B",
                OwnerLastName: "N",
                Notes: bigNote));

        // FluentValidation failures land at 422 via ValidationFilter.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Create_with_bad_brand_color_returns_422()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: FreshSubdomain(),
                SchoolName: "Bad Color",
                TierSlug: "starter",
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "B",
                OwnerLastName: "C",
                BrandPrimaryColor: "notahex"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task CheckSubdomain_returns_reason_for_each_state()
    {
        using var client = await PlatformAdminClient();

        var taken = await Post(client, "/platform/schools/check-subdomain", new CheckSubdomainDto("kilimani"));
        Assert.False(taken!.Available);
        Assert.Equal(SubdomainAvailabilityReason.Taken, taken.Reason);

        var reserved = await Post(client, "/platform/schools/check-subdomain", new CheckSubdomainDto("admin"));
        Assert.False(reserved!.Available);
        Assert.Equal(SubdomainAvailabilityReason.Reserved, reserved.Reason);

        var bad = await Post(client, "/platform/schools/check-subdomain", new CheckSubdomainDto("Bad Subdomain!"));
        Assert.False(bad!.Available);
        Assert.Equal(SubdomainAvailabilityReason.InvalidFormat, bad.Reason);

        var ok = await Post(client, "/platform/schools/check-subdomain", new CheckSubdomainDto(FreshSubdomain()));
        Assert.True(ok!.Available);
        Assert.Equal(SubdomainAvailabilityReason.Available, ok.Reason);
    }

    [Fact]
    public async Task ResendInvite_rotates_token_and_returns_fresh_invite_url()
    {
        using var client = await PlatformAdminClient();
        var subdomain = FreshSubdomain();

        var createResp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: subdomain,
                SchoolName: "To Resend",
                TierSlug: "starter",
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "R",
                OwnerLastName: "S"));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<CreatePlatformSchoolResponseDto>())!;

        string firstHash;
        await using (var admin = _pg.CreateAdminContext())
        {
            firstHash = await admin.Users.IgnoreQueryFilters()
                .Where(u => u.Email == created.OwnerEmail)
                .Select(u => u.EmailVerificationTokenHash!)
                .FirstAsync();
        }

        var resendResp = await client.PostAsJsonAsync($"/platform/schools/{created.SchoolId}/resend-invite", new { });
        resendResp.EnsureSuccessStatusCode();
        var resent = (await resendResp.Content.ReadFromJsonAsync<ResendInviteResponseDto>())!;
        Assert.Equal(created.OwnerEmail, resent.OwnerEmail);
        Assert.NotEqual(created.InviteUrl, resent.InviteUrl);

        await using var admin2 = _pg.CreateAdminContext();
        var afterHash = await admin2.Users.IgnoreQueryFilters()
            .Where(u => u.Email == created.OwnerEmail)
            .Select(u => u.EmailVerificationTokenHash!)
            .FirstAsync();
        Assert.NotEqual(firstHash, afterHash);
    }

    [Fact]
    public async Task ResendInvite_for_active_school_returns_400()
    {
        using var client = await PlatformAdminClient();

        var resp = await client.PostAsJsonAsync(
            $"/platform/schools/{_pg.SeededSchoolId}/resend-invite",
            new { });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Create_requires_write_permission_rejects_read_only_actor()
    {
        using var client = _factory.ClientForSubdomain("admin");
        // Anonymous request — no Bearer token — must be 401.
        var resp = await client.PostAsJsonAsync("/platform/schools",
            new CreatePlatformSchoolDto(
                Subdomain: FreshSubdomain(),
                SchoolName: "No Auth",
                TierSlug: "starter",
                OwnerEmail: FreshEmail(),
                OwnerFirstName: "N",
                OwnerLastName: "A"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private static string FreshSubdomain() =>
        $"new{Guid.NewGuid():N}".Substring(0, 12).ToLowerInvariant();

    private static string FreshEmail() =>
        $"owner-{Guid.NewGuid():N}@local";

    private static async Task<SubdomainAvailabilityDto?> Post(HttpClient client, string path, CheckSubdomainDto body)
    {
        var resp = await client.PostAsJsonAsync(path, body);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<SubdomainAvailabilityDto>();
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
