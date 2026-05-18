using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Common.Utils;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

// Phase 16 attack-surface smoke tests. Tenancy/RLS already has heavy
// coverage in TenancyTests; these probes target HTTP-layer threats: response
// headers, JWT forgery/replay, body-injected school_id, and PII sanitiser
// behaviour. They are intentionally fast (no Postgres roundtrips except where
// the asserted behaviour requires persistence).
[Collection("Soma")]
public sealed class SecurityTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private static readonly IReadOnlyList<string> StarterFeatures =
    [
        SomaFeatures.Students, SomaFeatures.Fees, SomaFeatures.Academics,
        SomaFeatures.Attendance, SomaFeatures.Timetable, SomaFeatures.Reports,
    ];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public SecurityTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Every_response_carries_defence_in_depth_headers()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.GetAsync("/health/live");

        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", resp.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", resp.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("camera=()", resp.Headers.GetValues("Permissions-Policy").Single());
        // X-Powered-By / Server are stripped if the host added them; not asserting
        // absence because Kestrel may not add them in the first place.
    }

    [Fact]
    public async Task Tampered_jwt_signature_rejected_with_401()
    {
        // Sign a JWT with a different key but valid claim shape.
        var bogus =
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9." +
            "eyJzdWIiOiJ0YW1wZXJlZCIsInJvbGVfc2x1ZyI6InNjaG9vbF9vd25lciIsInNjaG9vbF9pZCI6IjAwMDAwMDAwLTAwMDAtMDAwMC0wMDAwLTAwMDAwMDAwMDAwMCJ9." +
            "ThisSignatureWasNotProducedByOurServer";

        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bogus);

        var resp = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Jwt_for_different_school_subdomain_blocked_by_subdomain_match()
    {
        // Synthetic JWT scoped to a school the request subdomain does NOT match.
        var otherSchoolId = Guid.NewGuid();
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: otherSchoolId,
            roleSlug: "school_owner",
            permissions: [SomaPermissions.StudentsRead],
            features: StarterFeatures);

        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("/students");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Body_injected_school_id_is_ignored_when_creating_student()
    {
        var token = await LoginAndMintAsync();
        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Send a payload with an unexpected school_id property — DTOs don't
        // bind it, so it must be silently ignored. Persisted row's school_id
        // must equal the caller's tenant.
        var hostileSchoolId = Guid.NewGuid();
        var payload = new
        {
            admissionNumber = $"SEC{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant(),
            firstName = "Mass",
            lastName = "Assigned",
            dateOfBirth = "2010-01-01",
            gender = (int)Gender.Female,
            schoolId = hostileSchoolId, // bogus extra field
            school_id = hostileSchoolId, // bogus snake_case variant
        };

        var resp = await client.PostAsJsonAsync("/students", payload);
        resp.EnsureSuccessStatusCode();
        var body = (await resp.Content.ReadFromJsonAsync<JsonElement>())!;
        var createdId = body.GetProperty("id").GetGuid();

        await using var admin = _pg.CreateAdminContext();
        var stored = await admin.Students.IgnoreQueryFilters()
            .FirstAsync(s => s.Id == createdId);
        Assert.Equal(_pg.SeededSchoolId, stored.SchoolId);
        Assert.NotEqual(hostileSchoolId, stored.SchoolId);

        admin.Students.Remove(stored);
        await admin.SaveChangesAsync();
    }

    [Fact]
    public async Task Search_query_with_sql_metachars_is_safely_parameterised()
    {
        var token = await LoginAndMintAsync();
        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // EF parameterises ILIKE, so this should return an empty page rather
        // than 500 / DROP TABLE-equivalent damage. The probe asserts the
        // process survives plus the response is well-formed JSON.
        var classic = Uri.EscapeDataString("'; DROP TABLE students; --");
        var resp = await client.GetAsync($"/students?search={classic}");

        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("items", out _));

        // Confirm the table still exists by hitting list again with a benign filter.
        var follow = await client.GetAsync("/students");
        follow.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Sanitiser_strips_emails_and_long_digit_runs()
    {
        var sanitised = Sanitiser.Sanitise("Contact mama@example.com on 0712345678 about ID 123");
        Assert.DoesNotContain("mama@example.com", sanitised);
        Assert.DoesNotContain("0712345678", sanitised);
        Assert.Contains("about ID 123", sanitised); // short digit runs preserved
    }

    [Fact]
    public async Task Platform_token_has_no_school_id_claim_so_cannot_target_tenant_endpoints()
    {
        using var admin = _factory.ClientForSubdomain("admin");
        var login = await admin.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto("admin@soma.local", "change-me-in-prod"));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == SomaJwtClaims.SchoolId);

        // And the school scheme rejects it.
        using var school = _factory.ClientForSubdomain("kilimani");
        school.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        var resp = await school.GetAsync("/students");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private async Task<string> LoginAndMintAsync()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        return body.AccessToken;
    }
}
