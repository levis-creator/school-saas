using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class TierCapacityTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public TierCapacityTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Student_creation_is_rejected_with_409_when_at_cap()
    {
        using var client = await OwnerClient();
        var (originalMax, currentActive) = await SetStarterCapsAsync(maxStudents: null, maxStaff: null);
        var seatBudget = 2;
        // Set the cap to exactly the current active count + budget so we can
        // create `budget` more and then verify the next one fails.
        await SetStarterCapsAsync(maxStudents: currentActive + seatBudget, maxStaff: null);

        var ids = new List<Guid>();
        try
        {
            // Headroom: should succeed up to the cap.
            for (var i = 0; i < seatBudget; i++)
            {
                var resp = await client.PostAsJsonAsync("/students", new CreateStudentDto(
                    UniqueAdmission(), "Cap", $"Test{i}", null,
                    DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
                    Gender.Male, null));
                Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
                var dto = (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
                ids.Add(dto.Id);
            }

            // One past the cap: must be 409 with the structured capacity body.
            var overCap = await client.PostAsJsonAsync("/students", new CreateStudentDto(
                UniqueAdmission(), "Over", "Cap", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
                Gender.Male, null));
            Assert.Equal(HttpStatusCode.Conflict, overCap.StatusCode);
            var problem = await overCap.Content.ReadFromJsonAsync<CapacityProblemDetails>();
            Assert.Equal("tier_capacity_exceeded", problem!.Code);
            Assert.Equal("students", problem.CapacityType);
            Assert.Equal(currentActive + seatBudget, problem.Limit);
            Assert.Equal("starter", problem.TierSlug);
        }
        finally
        {
            await HardDeleteStudentsAsync(ids);
            await SetStarterCapsAsync(maxStudents: originalMax, maxStaff: null);
        }
    }

    [Fact]
    public async Task Student_creation_is_unlimited_when_tier_cap_is_null()
    {
        using var client = await OwnerClient();
        var (originalMax, _) = await SetStarterCapsAsync(maxStudents: null, maxStaff: null);

        Guid? createdId = null;
        try
        {
            var resp = await client.PostAsJsonAsync("/students", new CreateStudentDto(
                UniqueAdmission(), "Free", "Range", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
                Gender.Female, null));
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            createdId = (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!.Id;
        }
        finally
        {
            if (createdId is Guid id)
            {
                await HardDeleteStudentsAsync([id]);
            }
            await SetStarterCapsAsync(maxStudents: originalMax, maxStaff: null);
        }
    }

    [Fact]
    public async Task Deactivating_then_reactivating_a_student_re_runs_the_cap_check()
    {
        using var client = await OwnerClient();
        var (originalMax, currentActive) = await SetStarterCapsAsync(maxStudents: null, maxStaff: null);
        await SetStarterCapsAsync(maxStudents: currentActive + 1, maxStaff: null);

        // Create one student to exactly fill the slot we just opened.
        var resp = await client.PostAsJsonAsync("/students", new CreateStudentDto(
            UniqueAdmission(), "Re", "Activate", null,
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
            Gender.Male, null));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var subject = (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        try
        {
            // Deactivate (Withdrawn) — frees the slot.
            var subjectXmin = await GetCurrentXminAsync(subject.Id);
            var withdraw = await client.PatchAsJsonAsync($"/students/{subject.Id}",
                new UpdateStudentDto(
                    subject.FirstName, subject.LastName, subject.MiddleName,
                    subject.DateOfBirth, subject.Gender,
                    StudentStatus.Withdrawn, subjectXmin));
            withdraw.EnsureSuccessStatusCode();

            // Refill the slot with a different student.
            var filler = await client.PostAsJsonAsync("/students", new CreateStudentDto(
                UniqueAdmission(), "Slot", "Filler", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
                Gender.Female, null));
            Assert.Equal(HttpStatusCode.Created, filler.StatusCode);
            var fillerDto = (await filler.Content.ReadFromJsonAsync<StudentResponseDto>())!;

            // Now reactivating subject would push count over the cap → 409.
            var refreshed = await (await client.GetAsync($"/students/{subject.Id}"))
                .Content.ReadFromJsonAsync<StudentResponseDto>();
            var refreshedXmin = await GetCurrentXminAsync(subject.Id);
            var reactivate = await client.PatchAsJsonAsync($"/students/{subject.Id}",
                new UpdateStudentDto(
                    refreshed!.FirstName, refreshed.LastName, refreshed.MiddleName,
                    refreshed.DateOfBirth, refreshed.Gender,
                    StudentStatus.Active, refreshedXmin));
            Assert.Equal(HttpStatusCode.Conflict, reactivate.StatusCode);

            await HardDeleteStudentsAsync([fillerDto.Id]);
        }
        finally
        {
            await HardDeleteStudentsAsync([subject.Id]);
            await SetStarterCapsAsync(maxStudents: originalMax, maxStaff: null);
        }
    }

    // Helpers

    private async Task<(int? OriginalMaxStudents, int CurrentActiveStudents)> SetStarterCapsAsync(int? maxStudents, int? maxStaff)
    {
        await using var admin = _pg.CreateAdminContext();
        var tier = await admin.Set<SubscriptionTier>().FirstAsync(t => t.Slug == "starter");
        var original = tier.MaxStudents;
        tier.MaxStudents = maxStudents;
        tier.MaxStaff = maxStaff;
        var currentActive = await admin.Set<Student>()
            .IgnoreQueryFilters()
            .CountAsync(s => s.SchoolId == _pg.SeededSchoolId
                && s.Status == StudentStatus.Active
                && s.DeletedAt == null);
        await admin.SaveChangesAsync();
        return (original, currentActive);
    }

    // StudentResponseDto doesn't surface Xmin (it's an internal concurrency
    // token, not a public field). Tests need it to mint valid UpdateStudentDto
    // payloads, so read it directly off the row via the admin context — same
    // pattern as StudentsFlowTests.
    private async Task<uint> GetCurrentXminAsync(Guid studentId)
    {
        await using var admin = _pg.CreateAdminContext();
        var row = await admin.Students.IgnoreQueryFilters().FirstAsync(s => s.Id == studentId);
        return row.Xmin;
    }

    private async Task HardDeleteStudentsAsync(IReadOnlyList<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }
        await using var admin = _pg.CreateAdminContext();
        var rows = await admin.Set<Student>()
            .IgnoreQueryFilters()
            .Where(s => ids.Contains(s.Id))
            .ToListAsync();
        admin.RemoveRange(rows);
        await admin.SaveChangesAsync();
    }

    // Pattern matches CreateStudentDtoValidator: 3-50 chars of [A-Z0-9/-].
    private static string UniqueAdmission() =>
        $"CAP{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant();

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

    // Mirrors the structured ProblemDetails the middleware emits for a
    // TierCapacityExceededException so the test can read the extension fields
    // without resorting to JsonDocument indexing.
    private sealed record CapacityProblemDetails(
        string Code,
        [property: System.Text.Json.Serialization.JsonPropertyName("capacity_type")] string CapacityType,
        int Current,
        int Limit,
        [property: System.Text.Json.Serialization.JsonPropertyName("tier_slug")] string TierSlug,
        [property: System.Text.Json.Serialization.JsonPropertyName("tier_name")] string TierName);
}
