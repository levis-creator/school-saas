using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

// Linking a Student / Guardian to a user account (the relationships that the
// own-record / children data scopes key off).
[Collection("Soma")]
public sealed class StudentUserLinkTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public StudentUserLinkTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Link_then_unlink_student_user()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);
        var memberUserId = await AnyMemberUserIdAsync();

        var linkResp = await client.PutAsJsonAsync($"/students/{student.Id}/user", new LinkUserDto(memberUserId));
        linkResp.EnsureSuccessStatusCode();
        var linked = (await linkResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.Equal(memberUserId, linked.UserId);

        var fetched = await client.GetFromJsonAsync<StudentResponseDto>($"/students/{student.Id}");
        Assert.Equal(memberUserId, fetched!.UserId);

        var unlinkResp = await client.PutAsJsonAsync($"/students/{student.Id}/user", new LinkUserDto(null));
        unlinkResp.EnsureSuccessStatusCode();
        var unlinked = (await unlinkResp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
        Assert.Null(unlinked.UserId);

        await CleanupStudentAsync(student.Id);
    }

    [Fact]
    public async Task Link_student_user_rejects_a_non_member()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);

        var resp = await client.PutAsJsonAsync($"/students/{student.Id}/user", new LinkUserDto(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        await CleanupStudentAsync(student.Id);
    }

    [Fact]
    public async Task Link_student_user_rejects_a_user_already_linked_elsewhere()
    {
        using var client = await OwnerClient();
        var a = await CreateStudentAsync(client);
        var b = await CreateStudentAsync(client);
        var memberUserId = await AnyMemberUserIdAsync();

        (await client.PutAsJsonAsync($"/students/{a.Id}/user", new LinkUserDto(memberUserId))).EnsureSuccessStatusCode();
        var dup = await client.PutAsJsonAsync($"/students/{b.Id}/user", new LinkUserDto(memberUserId));
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        await CleanupStudentAsync(a.Id);
        await CleanupStudentAsync(b.Id);
    }

    [Fact]
    public async Task Link_then_unlink_guardian_user()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);
        var memberUserId = await AnyMemberUserIdAsync();

        var guardian = (await (await client.PostAsJsonAsync($"/students/{student.Id}/guardians",
            new CreateGuardianDto("Link", "Guardian", "+254700000044", null, "Mother", false)))
            .Content.ReadFromJsonAsync<GuardianResponseDto>())!;

        var linkResp = await client.PutAsJsonAsync(
            $"/students/{student.Id}/guardians/{guardian.Id}/user", new LinkUserDto(memberUserId));
        linkResp.EnsureSuccessStatusCode();
        var linked = (await linkResp.Content.ReadFromJsonAsync<GuardianResponseDto>())!;
        Assert.Equal(memberUserId, linked.UserId);

        var unlinkResp = await client.PutAsJsonAsync(
            $"/students/{student.Id}/guardians/{guardian.Id}/user", new LinkUserDto(null));
        unlinkResp.EnsureSuccessStatusCode();
        Assert.Null((await unlinkResp.Content.ReadFromJsonAsync<GuardianResponseDto>())!.UserId);

        await CleanupStudentAsync(student.Id);
    }

    // ---- helpers ----

    private async Task<Guid> AnyMemberUserIdAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.SchoolMemberships.IgnoreQueryFilters()
            .Where(m => m.SchoolId == _pg.SeededSchoolId)
            .Select(m => m.UserId)
            .FirstAsync();
    }

    private async Task<StudentResponseDto> CreateStudentAsync(HttpClient client)
    {
        var admission = $"ADM{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant();
        var resp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Link", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Male, null));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
    }

    private async Task CleanupStudentAsync(Guid studentId)
    {
        await using var admin = _pg.CreateAdminContext();
        var links = await admin.StudentGuardians.IgnoreQueryFilters().Where(sg => sg.StudentId == studentId).ToListAsync();
        admin.StudentGuardians.RemoveRange(links);
        var student = await admin.Students.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == studentId);
        if (student is not null)
        {
            admin.Students.Remove(student);
        }
        await admin.SaveChangesAsync();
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
