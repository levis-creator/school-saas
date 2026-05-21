using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class GuardiansFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public GuardiansFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Create_list_update_unlink_round_trip()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);
        var surname = $"Doe-{Guid.NewGuid():N}".Substring(0, 12);

        var createResp = await client.PostAsJsonAsync($"/students/{student.Id}/guardians",
            new CreateGuardianDto("Jane", surname, "+254700000001", "jane@example.com", "Mother", true));
        createResp.EnsureSuccessStatusCode();
        var guardian = (await createResp.Content.ReadFromJsonAsync<GuardianResponseDto>())!;
        Assert.True(guardian.IsPrimaryContact);
        Assert.True(guardian.Xmin > 0);

        var list = await client.GetFromJsonAsync<List<GuardianResponseDto>>($"/students/{student.Id}/guardians");
        Assert.Single(list!);
        Assert.Equal(guardian.Id, list![0].Id);

        var updateResp = await client.PatchAsJsonAsync($"/students/{student.Id}/guardians/{guardian.Id}",
            new UpdateGuardianDto("Janet", surname, "+254700000002", null, "Guardian", true, guardian.Xmin));
        updateResp.EnsureSuccessStatusCode();
        var updated = (await updateResp.Content.ReadFromJsonAsync<GuardianResponseDto>())!;
        Assert.Equal("Janet", updated.FirstName);
        Assert.Null(updated.Email);

        var deleteResp = await client.DeleteAsync($"/students/{student.Id}/guardians/{guardian.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var listAfter = await client.GetFromJsonAsync<List<GuardianResponseDto>>($"/students/{student.Id}/guardians");
        Assert.Empty(listAfter!);

        // Orphaned guardian is soft-deleted, so it no longer surfaces in search.
        var search = await client.GetFromJsonAsync<List<GuardianSearchItemDto>>($"/guardians?search={surname}");
        Assert.DoesNotContain(search!, g => g.Id == guardian.Id);

        await CleanupStudentAsync(student.Id);
    }

    [Fact]
    public async Task Setting_new_primary_clears_the_previous_primary()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);

        var first = (await (await client.PostAsJsonAsync($"/students/{student.Id}/guardians",
            new CreateGuardianDto("First", "Primary", "+254700000010", null, "Mother", true)))
            .Content.ReadFromJsonAsync<GuardianResponseDto>())!;
        var second = (await (await client.PostAsJsonAsync($"/students/{student.Id}/guardians",
            new CreateGuardianDto("Second", "Primary", "+254700000011", null, "Father", true)))
            .Content.ReadFromJsonAsync<GuardianResponseDto>())!;

        var list = (await client.GetFromJsonAsync<List<GuardianResponseDto>>($"/students/{student.Id}/guardians"))!;
        Assert.True(list.Single(g => g.Id == second.Id).IsPrimaryContact);
        Assert.False(list.Single(g => g.Id == first.Id).IsPrimaryContact);

        await CleanupStudentAsync(student.Id);
    }

    [Fact]
    public async Task Update_with_stale_xmin_returns_409()
    {
        using var client = await OwnerClient();
        var student = await CreateStudentAsync(client);

        var guardian = (await (await client.PostAsJsonAsync($"/students/{student.Id}/guardians",
            new CreateGuardianDto("Stale", "Guardian", "+254700000020", null, null, false)))
            .Content.ReadFromJsonAsync<GuardianResponseDto>())!;

        var firstUpdate = await client.PatchAsJsonAsync($"/students/{student.Id}/guardians/{guardian.Id}",
            new UpdateGuardianDto("StaleX", "Guardian", "+254700000020", null, null, false, guardian.Xmin));
        firstUpdate.EnsureSuccessStatusCode();

        var stale = await client.PatchAsJsonAsync($"/students/{student.Id}/guardians/{guardian.Id}",
            new UpdateGuardianDto("StaleY", "Guardian", "+254700000020", null, null, false, guardian.Xmin));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        await CleanupStudentAsync(student.Id);
    }

    [Fact]
    public async Task Link_existing_guardian_to_a_second_student()
    {
        using var client = await OwnerClient();
        var studentA = await CreateStudentAsync(client);
        var studentB = await CreateStudentAsync(client);
        var surname = $"Shared-{Guid.NewGuid():N}".Substring(0, 14);

        var guardian = (await (await client.PostAsJsonAsync($"/students/{studentA.Id}/guardians",
            new CreateGuardianDto("Shared", surname, "+254700000030", null, "Mother", true)))
            .Content.ReadFromJsonAsync<GuardianResponseDto>())!;

        var search = (await client.GetFromJsonAsync<List<GuardianSearchItemDto>>($"/guardians?search={surname}"))!;
        Assert.Contains(search, g => g.Id == guardian.Id);

        var linkResp = await client.PostAsJsonAsync($"/students/{studentB.Id}/guardians/link",
            new LinkGuardianDto(guardian.Id, true));
        linkResp.EnsureSuccessStatusCode();

        var listB = (await client.GetFromJsonAsync<List<GuardianResponseDto>>($"/students/{studentB.Id}/guardians"))!;
        Assert.Contains(listB, g => g.Id == guardian.Id && g.IsPrimaryContact);

        // Guardian is still linked to A, so A's list is unaffected.
        var listA = (await client.GetFromJsonAsync<List<GuardianResponseDto>>($"/students/{studentA.Id}/guardians"))!;
        Assert.Contains(listA, g => g.Id == guardian.Id);

        await CleanupStudentAsync(studentA.Id);
        await CleanupStudentAsync(studentB.Id);
    }

    [Fact]
    public async Task Guardian_endpoints_require_the_student_to_exist()
    {
        using var client = await OwnerClient();
        var resp = await client.GetAsync($"/students/{Guid.NewGuid()}/guardians");
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    private async Task<StudentResponseDto> CreateStudentAsync(HttpClient client)
    {
        var admission = $"ADM{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant();
        var resp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Guardian", "Owner", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Female, null));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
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

    // Hard-deletes the student and its guardian links (bypassing the soft-delete
    // interceptor) so the shared seeded DB stays clean between runs.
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
}
