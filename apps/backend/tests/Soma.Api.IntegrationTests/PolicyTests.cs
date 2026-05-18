using System.Net;
using System.Net.Http.Headers;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Features;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PolicyTests
{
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

    public PolicyTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Permission_policy_succeeds_when_jwt_carries_required_permission()
    {
        using var client = ClientWithToken(MintBursarToken(["fees.read"]));

        var resp = await client.GetAsync("/test/permission/fees-read");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Permission_policy_returns_403_when_jwt_lacks_permission_and_caller_is_not_owner()
    {
        // Bursar has fees.read but not students.delete; not school_owner so no bypass.
        using var client = ClientWithToken(MintBursarToken(["fees.read"]));

        var resp = await client.GetAsync("/test/permission/students-delete");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Permission_policy_school_owner_bypasses_explicit_permission_claim()
    {
        // school_owner has NO permission claims here — the role_slug alone must
        // satisfy the policy (§6: owner bypasses individual permission checks).
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "school_owner",
            permissions: [],
            features: StarterFeatures);

        using var client = ClientWithToken(token);
        var resp = await client.GetAsync("/test/permission/students-delete");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Feature_policy_succeeds_when_tier_includes_feature()
    {
        // Starter tier includes feature:reports.
        using var client = ClientWithToken(MintBursarToken(["fees.read"]));

        var resp = await client.GetAsync("/test/feature/reports");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Feature_policy_returns_402_with_upgrade_header_when_tier_lacks_feature()
    {
        // Starter does not include feature:analytics — only Pro does.
        using var client = ClientWithToken(MintBursarToken(["fees.read"]));

        var resp = await client.GetAsync("/test/feature/analytics");

        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Upgrade-Feature", out var values));
        Assert.Equal(SomaFeatures.Analytics, values!.Single());

        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("feature_not_available", body);
        Assert.Contains(SomaFeatures.Analytics, body);
    }

    [Fact]
    public async Task SubdomainMatch_returns_403_when_jwt_school_id_does_not_match_current_subdomain()
    {
        // Forge a JWT with a school_id that is NOT the seeded kilimani school.
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: Guid.NewGuid(),
            roleSlug: "bursar",
            permissions: ["fees.read"],
            features: StarterFeatures);

        using var client = ClientWithToken(token);

        // /me is gated by SubdomainMatch — the JWT carries a different school
        // than the kilimani subdomain resolves to.
        var resp = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    private string MintBursarToken(IReadOnlyList<string> permissions) =>
        TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "bursar",
            permissions: permissions,
            features: StarterFeatures);

    private HttpClient ClientWithToken(string accessToken)
    {
        var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }
}
