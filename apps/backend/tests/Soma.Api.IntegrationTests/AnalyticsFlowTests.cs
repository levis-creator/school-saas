using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Modules.Analytics.Dtos;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AnalyticsFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private static readonly IReadOnlyList<string> ProFeatures =
    [
        SomaFeatures.Students, SomaFeatures.Fees, SomaFeatures.Academics,
        SomaFeatures.Attendance, SomaFeatures.Timetable, SomaFeatures.Reports,
        SomaFeatures.Communications, SomaFeatures.BulkSms, SomaFeatures.AuditLog,
        SomaFeatures.DataExport, SomaFeatures.IdCards, SomaFeatures.CustomRoles,
        SomaFeatures.Analytics, SomaFeatures.WhatsApp,
    ];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public AnalyticsFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Analytics_dashboard_returns_402_when_tier_lacks_feature()
    {
        // Seeded school is on Starter — analytics is Pro-only.
        using var client = await OwnerClient();

        var resp = await client.GetAsync("/analytics/dashboard");

        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Upgrade-Feature", out var values));
        Assert.Equal(SomaFeatures.Analytics, values.First());
    }

    [Fact]
    public async Task Analytics_dashboard_returns_aggregates_when_pro_features_present()
    {
        using var client = ClientWithProFeatures();

        var resp = await client.GetAsync("/analytics/dashboard");

        resp.EnsureSuccessStatusCode();
        var body = (await resp.Content.ReadFromJsonAsync<AnalyticsDashboardDto>())!;
        Assert.NotNull(body.Enrollment);
        Assert.NotNull(body.Fees);
        Assert.NotNull(body.Attendance);
        Assert.True(body.Attendance.From < body.Attendance.To);
        Assert.InRange(body.Attendance.PresentRate, 0d, 1d);
    }

    [Fact]
    public async Task Analytics_dashboard_returns_403_when_permission_missing()
    {
        // Pro features but no analytics.read permission.
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "subject_teacher",
            permissions: [],
            features: ProFeatures);

        var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("/analytics/dashboard");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Analytics_dashboard_anon_returns_401()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.GetAsync("/analytics/dashboard");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private HttpClient ClientWithProFeatures()
    {
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "school_owner",
            permissions: [SomaPermissions.AnalyticsRead],
            features: ProFeatures);

        var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }
}
