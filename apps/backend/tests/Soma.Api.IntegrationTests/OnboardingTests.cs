using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class OnboardingTests
{
    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public OnboardingTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Public_pricing_returns_three_tiers_in_sort_order()
    {
        using var client = _factory.ClientForHost("lvh.me");

        var resp = await client.GetAsync("/public/pricing");
        resp.EnsureSuccessStatusCode();

        var tiers = await resp.Content.ReadFromJsonAsync<List<SubscriptionTierDto>>();
        Assert.NotNull(tiers);
        Assert.Equal(3, tiers!.Count);
        Assert.Equal(new[] { "starter", "growth", "pro" }, tiers.Select(t => t.Slug));
    }

    [Fact]
    public async Task Availability_returns_false_for_seeded_and_reserved_subdomains()
    {
        using var client = _factory.ClientForHost("lvh.me");

        var seeded = await client.GetFromJsonAsync<SubdomainAvailabilityDto>("/public/schools/availability?subdomain=kilimani");
        Assert.NotNull(seeded);
        Assert.False(seeded!.Available);

        var reserved = await client.GetFromJsonAsync<SubdomainAvailabilityDto>("/public/schools/availability?subdomain=admin");
        Assert.NotNull(reserved);
        Assert.False(reserved!.Available);

        var fresh = await client.GetFromJsonAsync<SubdomainAvailabilityDto>($"/public/schools/availability?subdomain=fresh-{Guid.NewGuid():N}".ToLowerInvariant());
        Assert.NotNull(fresh);
        Assert.True(fresh!.Available);
    }

    [Fact]
    public async Task Register_then_verify_activates_school_and_owner()
    {
        var subdomain = $"reg{Guid.NewGuid():N}".Substring(0, 12).ToLowerInvariant();
        var email = $"owner-{Guid.NewGuid():N}@local";

        using var client = _factory.ClientForHost("lvh.me");

        var registerResp = await client.PostAsJsonAsync("/public/schools/register",
            new RegisterSchoolDto(
                Subdomain: subdomain,
                SchoolName: "Test School",
                OwnerEmail: email,
                OwnerFirstName: "Test",
                OwnerLastName: "Owner",
                OwnerPassword: "Sup3rSecret!"));

        registerResp.EnsureSuccessStatusCode();
        var register = await registerResp.Content.ReadFromJsonAsync<RegisterSchoolResponseDto>();
        Assert.NotNull(register);
        Assert.Equal(subdomain, register!.Subdomain);
        Assert.Contains("token=", register.VerifyUrl);

        // School should exist in PendingVerification status.
        await using (var admin = _pg.CreateAdminContext())
        {
            var school = await admin.Schools.FirstAsync(s => s.Subdomain == subdomain);
            Assert.Equal(SchoolStatus.PendingVerification, school.Status);

            var user = await admin.Users.IgnoreQueryFilters().FirstAsync(u => u.Email == email);
            Assert.Equal(UserStatus.PendingVerification, user.Status);
            Assert.False(string.IsNullOrEmpty(user.EmailVerificationTokenHash));
        }

        // Extract the token from VerifyUrl.
        var token = register.VerifyUrl.Split("token=")[1];

        var verifyResp = await client.PostAsJsonAsync("/public/schools/verify", new VerifySchoolDto(token));
        Assert.Equal(HttpStatusCode.NoContent, verifyResp.StatusCode);

        await using (var admin = _pg.CreateAdminContext())
        {
            var school = await admin.Schools.FirstAsync(s => s.Subdomain == subdomain);
            Assert.Equal(SchoolStatus.Active, school.Status);

            var user = await admin.Users.IgnoreQueryFilters().FirstAsync(u => u.Email == email);
            Assert.Equal(UserStatus.Active, user.Status);
            Assert.NotNull(user.EmailVerifiedAt);
            Assert.Null(user.EmailVerificationTokenHash);
        }
    }

    [Fact]
    public async Task Register_with_taken_subdomain_returns_409()
    {
        using var client = _factory.ClientForHost("lvh.me");

        var resp = await client.PostAsJsonAsync("/public/schools/register",
            new RegisterSchoolDto(
                Subdomain: "kilimani",
                SchoolName: "Conflict",
                OwnerEmail: $"conflict-{Guid.NewGuid():N}@local",
                OwnerFirstName: "C",
                OwnerLastName: "X",
                OwnerPassword: "Sup3rSecret!"));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Verify_with_invalid_token_returns_400()
    {
        using var client = _factory.ClientForHost("lvh.me");

        var resp = await client.PostAsJsonAsync("/public/schools/verify", new VerifySchoolDto("not-a-real-token"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}
