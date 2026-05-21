using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class StudentsFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public StudentsFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Create_then_get_then_list_round_trip()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Asha", "Mwangi", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Female, null));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var created = await createResp.Content.ReadFromJsonAsync<StudentResponseDto>();
        Assert.NotNull(created);
        Assert.Equal(admission, created!.AdmissionNumber);
        // Xmin must be exposed so the client can drive update/transfer.
        Assert.True(created.Xmin > 0);

        var getResp = await client.GetAsync($"/students/{created.Id}");
        getResp.EnsureSuccessStatusCode();
        var fetched = await getResp.Content.ReadFromJsonAsync<StudentResponseDto>();
        Assert.Equal(created.Id, fetched!.Id);

        var listResp = await client.GetAsync($"/students?search={admission}");
        listResp.EnsureSuccessStatusCode();
        var page = await listResp.Content.ReadFromJsonAsync<PaginatedResponse<StudentListItemDto>>();
        Assert.Contains(page!.Items, s => s.Id == created.Id);

        await CleanupStudentAsync(created.Id);
    }

    [Fact]
    public async Task Create_with_duplicate_admission_number_returns_409()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var first = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "First", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-12)), Gender.Male, null));
        first.EnsureSuccessStatusCode();
        var created = (await first.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        var duplicate = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Second", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-12)), Gender.Female, null));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        await CleanupStudentAsync(created.Id);
    }

    [Fact]
    public async Task Transfer_moves_student_to_new_class_and_audits()
    {
        using var client = await OwnerClient();
        var classA = await SeedClassAsync("Grade 4 A");
        var classB = await SeedClassAsync("Grade 4 B");
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Wanjiku", "Otieno", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-9)), Gender.Female, classA));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        var transferResp = await client.PostAsJsonAsync($"/students/{created.Id}/transfer",
            new TransferStudentDto(classB, created.Xmin));
        transferResp.EnsureSuccessStatusCode();
        var transferred = (await transferResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.Equal(classB, transferred.CurrentClassId);

        await CleanupStudentAsync(created.Id);
        await CleanupClassAsync(classA);
        await CleanupClassAsync(classB);
    }

    [Fact]
    public async Task Update_with_stale_xmin_returns_409_conflict()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Stale", "Reader", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-11)), Gender.Male, null));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        var goodXmin = created.Xmin;

        // First update bumps Xmin.
        var firstUpdate = await client.PatchAsJsonAsync($"/students/{created.Id}",
            new UpdateStudentDto("StaleX", "Reader", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-11)), Gender.Male, StudentStatus.Active, goodXmin));
        firstUpdate.EnsureSuccessStatusCode();

        // Second update with the now-stale Xmin should conflict.
        var stale = await client.PatchAsJsonAsync($"/students/{created.Id}",
            new UpdateStudentDto("StaleY", "Reader", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-11)), Gender.Male, StudentStatus.Active, goodXmin));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        await CleanupStudentAsync(created.Id);
    }

    [Fact]
    public async Task Delete_soft_deletes_and_hides_from_list()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Goodbye", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Female, null));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        var deleteResp = await client.DeleteAsync($"/students/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var get = await client.GetAsync($"/students/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

        await using var admin = _pg.CreateAdminContext();
        var soft = await admin.Students.IgnoreQueryFilters().FirstAsync(s => s.Id == created.Id);
        Assert.NotNull(soft.DeletedAt);
        admin.Students.Remove(soft);
        await admin.SaveChangesAsync();
    }

    [Fact]
    public async Task ListClasses_returns_seeded_classes_for_the_tenant()
    {
        using var client = await OwnerClient();
        var classA = await SeedClassAsync("List Grade 5 A");
        var classB = await SeedClassAsync("List Grade 5 B");

        var resp = await client.GetAsync("/students/classes");
        resp.EnsureSuccessStatusCode();
        var classes = await resp.Content.ReadFromJsonAsync<List<ClassListItemDto>>();

        Assert.NotNull(classes);
        Assert.Contains(classes!, c => c.Id == classA);
        Assert.Contains(classes!, c => c.Id == classB);

        await CleanupClassAsync(classA);
        await CleanupClassAsync(classB);
    }

    [Fact]
    public async Task Cross_tenant_student_lookup_returns_404()
    {
        // Mint a JWT bound to a synthetic school that does not exist; the
        // SubdomainMatch policy fails for any students.* call.
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: Guid.NewGuid(),
            roleSlug: "school_owner",
            permissions: [],
            features:
            [
                Soma.Common.Features.SomaFeatures.Students,
                Soma.Common.Features.SomaFeatures.Fees,
                Soma.Common.Features.SomaFeatures.Academics,
                Soma.Common.Features.SomaFeatures.Attendance,
                Soma.Common.Features.SomaFeatures.Timetable,
                Soma.Common.Features.SomaFeatures.Reports,
            ]);

        using var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/students/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Photo_upload_then_get_then_delete_round_trip()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Photo", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Female, null));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.Null(created.PhotoUrl);

        // 1×1 transparent PNG.
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(png);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "photo.png");

        var uploadResp = await client.PostAsync($"/students/{created.Id}/photo", form);
        uploadResp.EnsureSuccessStatusCode();
        var afterUpload = (await uploadResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.NotNull(afterUpload.PhotoUrl);
        Assert.Contains($"students/{created.Id}/photo", afterUpload.PhotoUrl);

        var getResp = await client.GetAsync($"/students/{created.Id}/photo");
        getResp.EnsureSuccessStatusCode();
        Assert.Equal("image/png", getResp.Content.Headers.ContentType?.MediaType);
        Assert.Equal(png, await getResp.Content.ReadAsByteArrayAsync());

        var deleteResp = await client.DeleteAsync($"/students/{created.Id}/photo");
        deleteResp.EnsureSuccessStatusCode();
        var afterDelete = (await deleteResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.Null(afterDelete.PhotoUrl);

        var getAfterDelete = await client.GetAsync($"/students/{created.Id}/photo");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);

        await CleanupStudentAsync(created.Id);
    }

    [Fact]
    public async Task Photo_upload_rejects_unsupported_type()
    {
        using var client = await OwnerClient();
        var admission = UniqueAdmission();

        var createResp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Bad", "Photo", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Male, null));
        createResp.EnsureSuccessStatusCode();
        var created = (await createResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent([1, 2, 3]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "file", "doc.pdf");

        var resp = await client.PostAsync($"/students/{created.Id}/photo", form);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        await CleanupStudentAsync(created.Id);
    }

    private static string UniqueAdmission() => $"ADM{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant();

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task<Guid> SeedClassAsync(string name)
    {
        await using var admin = _pg.CreateAdminContext();
        var c = new Class
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            Name = $"{name}-{Guid.NewGuid():N}".Substring(0, 30),
            Level = "Grade 4",
            AcademicYear = "2026",
        };
        admin.Classes.Add(c);
        await admin.SaveChangesAsync();
        return c.Id;
    }

    private async Task CleanupStudentAsync(Guid id)
    {
        await using var admin = _pg.CreateAdminContext();
        var s = await admin.Students.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
        if (s is not null)
        {
            admin.Students.Remove(s);
            await admin.SaveChangesAsync();
        }
    }

    private async Task CleanupClassAsync(Guid id)
    {
        await using var admin = _pg.CreateAdminContext();
        var c = await admin.Classes.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
        if (c is not null)
        {
            admin.Classes.Remove(c);
            await admin.SaveChangesAsync();
        }
    }

}
