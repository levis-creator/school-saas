using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Common.Features;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AuditLogEndpointTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private static readonly IReadOnlyList<string> GrowthFeatures =
    [
        SomaFeatures.Students, SomaFeatures.Fees, SomaFeatures.Academics,
        SomaFeatures.Attendance, SomaFeatures.Timetable, SomaFeatures.Reports,
        SomaFeatures.Communications, SomaFeatures.BulkSms, SomaFeatures.AuditLog,
        SomaFeatures.DataExport, SomaFeatures.IdCards, SomaFeatures.CustomRoles,
    ];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public AuditLogEndpointTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Audit_log_returns_402_when_tier_lacks_audit_log_feature()
    {
        // Seeded school is on Starter tier which does NOT include feature:audit_log.
        using var client = await OwnerClient();

        var resp = await client.GetAsync("/audit-log");

        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
        Assert.True(resp.Headers.TryGetValues("X-Upgrade-Feature", out var values));
        Assert.Equal(SomaFeatures.AuditLog, values!.Single());
    }

    [Fact]
    public async Task Audit_log_returns_paginated_results_when_feature_is_synthesised_in_jwt()
    {
        // Mint a JWT with the Growth tier features (which include audit_log) for
        // the seeded owner so we can exercise the endpoint without changing the
        // school's subscription tier in the database.
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "school_owner",
            permissions: [],
            features: GrowthFeatures);

        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("/audit-log?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<PaginatedResponse<AuditLogListItemDto>>();
        Assert.NotNull(body);
        Assert.Equal(1, body!.Page);
        Assert.Equal(10, body.PageSize);
        Assert.NotNull(body.Items);
    }

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }
}
