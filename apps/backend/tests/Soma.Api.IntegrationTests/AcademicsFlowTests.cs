using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Academics.Dtos;
using Soma.Modules.Academics.Entities;
using Soma.Modules.Academics.Grading;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AcademicsFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public AcademicsFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Theory]
    [InlineData(95, 100, "A")]
    [InlineData(80, 100, "A")]
    [InlineData(75, 100, "A-")]
    [InlineData(50, 100, "C")]
    [InlineData(29, 100, "E")]
    public void EightFourFour_grader_returns_expected_band(decimal score, decimal max, string expected) =>
        Assert.Equal(expected, EightFourFourGrader.Grade(score, max));

    [Fact]
    public async Task Create_exam_then_enter_marks_then_list_round_trip()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();
        var (studentA, studentB) = (await SeedStudentAsync(classId), await SeedStudentAsync(classId));

        var examResp = await client.PostAsJsonAsync("/exams",
            new CreateExamDto(classId, $"Mid-Term {Guid.NewGuid():N}".Substring(0, 14),
                "2026", "Term 1",
                DateOnly.FromDateTime(DateTime.UtcNow), GradingSystem.EightFourFour));
        Assert.Equal(HttpStatusCode.Created, examResp.StatusCode);
        var exam = (await examResp.Content.ReadFromJsonAsync<ExamResponseDto>())!;

        var marksResp = await client.PostAsJsonAsync($"/exams/{exam.Id}/marks",
            new MarksEntryDto([
                new MarkEntryItemDto(studentA, "Math", 90m, 100m),
                new MarkEntryItemDto(studentA, "English", 70m, 100m),
                new MarkEntryItemDto(studentB, "Math", 65m, 100m),
                new MarkEntryItemDto(studentB, "English", 80m, 100m),
            ]));
        marksResp.EnsureSuccessStatusCode();
        var marks = (await marksResp.Content.ReadFromJsonAsync<List<MarkResponseDto>>())!;
        Assert.Equal(4, marks.Count);

        var grades = marks.ToDictionary(m => (m.StudentId, m.Subject), m => m.Grade);
        Assert.Equal("A", grades[(studentA, "Math")]);
        Assert.Equal("B+", grades[(studentA, "English")]);
        Assert.Equal("B", grades[(studentB, "Math")]);
        Assert.Equal("A", grades[(studentB, "English")]);

        // Positions: per-subject ranking. Student A leads Math, Student B leads English.
        var listResp = await client.GetAsync($"/exams/{exam.Id}/marks?studentId={studentA}");
        var aMarks = (await listResp.Content.ReadFromJsonAsync<List<MarkResponseDto>>())!;
        Assert.Equal(1, aMarks.First(m => m.Subject == "Math").Position);
        Assert.Equal(2, aMarks.First(m => m.Subject == "English").Position);

        await CleanupAsync(exam.Id, classId, [studentA, studentB]);
    }

    [Fact]
    public async Task Generate_report_card_renders_pdf_and_returns_signed_url()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();
        var student = await SeedStudentAsync(classId);

        var examResp = await client.PostAsJsonAsync("/exams",
            new CreateExamDto(classId, $"End-Term {Guid.NewGuid():N}".Substring(0, 14),
                "2026", "Term 1",
                DateOnly.FromDateTime(DateTime.UtcNow), GradingSystem.EightFourFour));
        var exam = (await examResp.Content.ReadFromJsonAsync<ExamResponseDto>())!;

        await client.PostAsJsonAsync($"/exams/{exam.Id}/marks",
            new MarksEntryDto([
                new MarkEntryItemDto(student, "Math", 88m, 100m),
                new MarkEntryItemDto(student, "English", 75m, 100m),
                new MarkEntryItemDto(student, "Science", 92m, 100m),
            ]));

        var genResp = await client.PostAsync($"/exams/{exam.Id}/students/{student}/report-card", content: null);
        genResp.EnsureSuccessStatusCode();
        var job = (await genResp.Content.ReadFromJsonAsync<ReportCardJobResponseDto>())!;
        Assert.Contains($"report-cards/{_pg.SeededSchoolId}", job.JobId);

        var linkResp = await client.GetAsync($"/exams/{exam.Id}/students/{student}/report-card");
        linkResp.EnsureSuccessStatusCode();
        var link = (await linkResp.Content.ReadFromJsonAsync<ReportCardLinkDto>())!;
        Assert.Equal(student, link.StudentId);
        Assert.False(string.IsNullOrEmpty(link.SignedUrl));
        Assert.True(link.ExpiresAt > DateTimeOffset.UtcNow);

        // Verify the artifact actually exists on disk (LocalStorageService writes to ./storage/).
        var expectedPath = Path.Combine(AppContext.BaseDirectory, "storage", job.JobId);
        // The file is also reachable via a path under cwd/storage; check both possibilities.
        var alternate = Path.Combine(Directory.GetCurrentDirectory(), "storage", job.JobId);
        Assert.True(File.Exists(expectedPath) || File.Exists(alternate),
            $"Expected report-card PDF at '{expectedPath}' or '{alternate}'.");

        await CleanupAsync(exam.Id, classId, [student]);
    }

    private async Task<Guid> SeedClassAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var c = new Class
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            Name = $"Grade-{Guid.NewGuid():N}".Substring(0, 20),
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
            AdmissionNumber = $"ADM{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant(),
            FirstName = "Test",
            LastName = "Pupil",
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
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

    private async Task CleanupAsync(Guid examId, Guid classId, IEnumerable<Guid> studentIds)
    {
        await using var admin = _pg.CreateAdminContext();
        var marks = await admin.Marks.IgnoreQueryFilters()
            .Where(m => m.ExamId == examId).ToListAsync();
        admin.Marks.RemoveRange(marks);

        var exam = await admin.Exams.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == examId);
        if (exam is not null)
        {
            admin.Exams.Remove(exam);
        }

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
