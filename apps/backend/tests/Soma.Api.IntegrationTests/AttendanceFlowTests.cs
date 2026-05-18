using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Attendance.Dtos;
using Soma.Modules.Attendance.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AttendanceFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public AttendanceFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Mark_then_list_for_class_day_round_trip()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();
        var (a, b) = (await SeedStudentAsync(classId), await SeedStudentAsync(classId));
        var date = DateOnly.FromDateTime(DateTime.UtcNow);

        var markResp = await client.PostAsJsonAsync("/attendance",
            new MarkAttendanceDto(classId, date,
            [
                new MarkAttendanceEntryDto(a, AttendanceStatus.Present, null),
                new MarkAttendanceEntryDto(b, AttendanceStatus.Absent, "Sick"),
            ]));
        markResp.EnsureSuccessStatusCode();

        var listResp = await client.GetAsync($"/attendance/classes/{classId}/{date:yyyy-MM-dd}");
        listResp.EnsureSuccessStatusCode();
        var list = (await listResp.Content.ReadFromJsonAsync<List<AttendanceRecordDto>>())!;
        Assert.Equal(2, list.Count);
        Assert.Contains(list, r => r.StudentId == a && r.Status == AttendanceStatus.Present);
        Assert.Contains(list, r => r.StudentId == b && r.Status == AttendanceStatus.Absent);

        await CleanupAsync(classId, [a, b]);
    }

    [Fact]
    public async Task Mark_is_upsertable_for_same_student_day()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();
        var s = await SeedStudentAsync(classId);
        var date = DateOnly.FromDateTime(DateTime.UtcNow);

        await client.PostAsJsonAsync("/attendance",
            new MarkAttendanceDto(classId, date,
            [
                new MarkAttendanceEntryDto(s, AttendanceStatus.Absent, "Forgot uniform"),
            ]));
        // Amend — same student, same date, different status. Should overwrite.
        var amendResp = await client.PostAsJsonAsync("/attendance",
            new MarkAttendanceDto(classId, date,
            [
                new MarkAttendanceEntryDto(s, AttendanceStatus.Late, null),
            ]));
        amendResp.EnsureSuccessStatusCode();

        await using var admin = _pg.CreateAdminContext();
        var rows = await admin.AttendanceRecords.IgnoreQueryFilters()
            .Where(r => r.StudentId == s && r.Date == date)
            .ToListAsync();
        Assert.Single(rows);
        Assert.Equal(AttendanceStatus.Late, rows[0].Status);

        await CleanupAsync(classId, [s]);
    }

    private async Task<Guid> SeedClassAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var c = new Class
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            Name = $"Att-{Guid.NewGuid():N}".Substring(0, 20),
            Level = "Grade 4",
            AcademicYear = "2026",
        };
        admin.Classes.Add(c);
        await admin.SaveChangesAsync();
        return c.Id;
    }

    private async Task<Guid> SeedStudentAsync(Guid classId)
    {
        await using var admin = _pg.CreateAdminContext();
        var s = new Student
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            AdmissionNumber = $"ATT{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant(),
            FirstName = "Att", LastName = "Test",
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-9)),
            Gender = Gender.Female,
            Status = StudentStatus.Active,
            CurrentClassId = classId,
        };
        admin.Students.Add(s);
        await admin.SaveChangesAsync();
        return s.Id;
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

    private async Task CleanupAsync(Guid classId, IEnumerable<Guid> studentIds)
    {
        await using var admin = _pg.CreateAdminContext();
        var rows = await admin.AttendanceRecords.IgnoreQueryFilters()
            .Where(r => r.ClassId == classId).ToListAsync();
        admin.AttendanceRecords.RemoveRange(rows);
        var students = await admin.Students.IgnoreQueryFilters()
            .Where(s => studentIds.Contains(s.Id)).ToListAsync();
        admin.Students.RemoveRange(students);
        var cls = await admin.Classes.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == classId);
        if (cls is not null)
        {
            admin.Classes.Remove(cls);
        }
        await admin.SaveChangesAsync();
    }
}
