using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

// Verifies role data-scoping: students.read sees the full roster, while
// students.read.own / students.read.children narrow the data to the caller's
// own linked record / their children, on both /students and the guardian
// sub-resource.
[Collection("Soma")]
public sealed class StudentDataScopeTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private static readonly string[] Features = [SomaFeatures.Students];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public StudentDataScopeTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Student_read_own_sees_only_their_linked_record()
    {
        using var owner = await OwnerClient();
        var mine = await CreateStudentAsync(owner);
        var other = await CreateStudentAsync(owner);

        var userId = Guid.NewGuid();
        await LinkStudentToUserAsync(mine.Id, userId);

        using var client = ScopedClient(userId, "student", SomaPermissions.StudentsReadOwn);

        var page = await client.GetFromJsonAsync<Paginated>($"/students?pageSize=200");
        Assert.Contains(page!.Items, s => s.Id == mine.Id);
        Assert.DoesNotContain(page.Items, s => s.Id == other.Id);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/students/{mine.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/students/{other.Id}")).StatusCode);

        await CleanupStudentAsync(mine.Id);
        await CleanupStudentAsync(other.Id);
    }

    [Fact]
    public async Task Parent_read_children_sees_only_their_children()
    {
        using var owner = await OwnerClient();
        var child = await CreateStudentAsync(owner);
        var stranger = await CreateStudentAsync(owner);

        var parentUserId = Guid.NewGuid();
        var guardianId = await LinkGuardianToUserAsync(child.Id, parentUserId);

        using var client = ScopedClient(parentUserId, "parent", SomaPermissions.StudentsReadChildren);

        var page = await client.GetFromJsonAsync<Paginated>($"/students?pageSize=200");
        Assert.Contains(page!.Items, s => s.Id == child.Id);
        Assert.DoesNotContain(page.Items, s => s.Id == stranger.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/students/{stranger.Id}")).StatusCode);

        // Guardian sub-resource is scoped too: own child OK, stranger 404.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/students/{child.Id}/guardians")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/students/{stranger.Id}/guardians")).StatusCode);

        await CleanupGuardianAsync(guardianId);
        await CleanupStudentAsync(child.Id);
        await CleanupStudentAsync(stranger.Id);
    }

    [Fact]
    public async Task Full_read_sees_the_entire_roster()
    {
        using var owner = await OwnerClient();
        var a = await CreateStudentAsync(owner);
        var b = await CreateStudentAsync(owner);

        using var client = ScopedClient(Guid.NewGuid(), "class_teacher", SomaPermissions.StudentsRead);

        var page = await client.GetFromJsonAsync<Paginated>($"/students?pageSize=200");
        Assert.Contains(page!.Items, s => s.Id == a.Id);
        Assert.Contains(page.Items, s => s.Id == b.Id);

        await CleanupStudentAsync(a.Id);
        await CleanupStudentAsync(b.Id);
    }

    [Fact]
    public async Task Scoped_reader_cannot_search_guardians()
    {
        // Guardian search powers the link flow and is gated on write, so a
        // scoped (parent) reader is forbidden — closes the tenant-wide leak.
        using var client = ScopedClient(Guid.NewGuid(), "parent", SomaPermissions.StudentsReadChildren);
        var resp = await client.GetAsync("/guardians?search=a");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Parent_scope_handles_many_to_many_guardianship()
    {
        using var owner = await OwnerClient();
        var childA = await CreateStudentAsync(owner);
        var sharedChild = await CreateStudentAsync(owner); // guarded by both parents
        var otherChild = await CreateStudentAsync(owner);

        var parentP = Guid.NewGuid();
        var parentQ = Guid.NewGuid();

        // P guards two children (A + the shared one); Q guards the shared one +
        // another. The shared child therefore has two guardians.
        var guardianP = await CreateGuardianForUserAsync(parentP, childA.Id, sharedChild.Id);
        var guardianQ = await CreateGuardianForUserAsync(parentQ, sharedChild.Id, otherChild.Id);

        using var pClient = ScopedClient(parentP, "parent", SomaPermissions.StudentsReadChildren);
        var pPage = await pClient.GetFromJsonAsync<Paginated>("/students?pageSize=200");
        // One guardian → multiple children: P sees both A and the shared child.
        Assert.Contains(pPage!.Items, s => s.Id == childA.Id);
        Assert.Contains(pPage.Items, s => s.Id == sharedChild.Id);
        Assert.DoesNotContain(pPage.Items, s => s.Id == otherChild.Id);

        using var qClient = ScopedClient(parentQ, "parent", SomaPermissions.StudentsReadChildren);
        var qPage = await qClient.GetFromJsonAsync<Paginated>("/students?pageSize=200");
        // Multiple guardians per child: the shared child is visible to Q too,
        // but A (guarded only by P) is not.
        Assert.Contains(qPage!.Items, s => s.Id == sharedChild.Id);
        Assert.Contains(qPage.Items, s => s.Id == otherChild.Id);
        Assert.DoesNotContain(qPage.Items, s => s.Id == childA.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await qClient.GetAsync($"/students/{childA.Id}")).StatusCode);

        await CleanupGuardianAsync(guardianP);
        await CleanupGuardianAsync(guardianQ);
        await CleanupStudentAsync(childA.Id);
        await CleanupStudentAsync(sharedChild.Id);
        await CleanupStudentAsync(otherChild.Id);
    }

    // ---- helpers ----

    private HttpClient ScopedClient(Guid userId, string roleSlug, params string[] permissions)
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var token = TestJwt.MintSchoolToken(_factory.Services, userId, _pg.SeededSchoolId, roleSlug, permissions, Features);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<StudentResponseDto> CreateStudentAsync(HttpClient client)
    {
        var admission = $"ADM{Guid.NewGuid():N}".Substring(0, 12).ToUpperInvariant();
        var resp = await client.PostAsJsonAsync("/students",
            new CreateStudentDto(admission, "Scope", "Test", null,
                DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)), Gender.Female, null));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<StudentResponseDto>())!;
    }

    private async Task LinkStudentToUserAsync(Guid studentId, Guid userId)
    {
        await using var admin = _pg.CreateAdminContext();
        var student = await admin.Students.IgnoreQueryFilters().FirstAsync(s => s.Id == studentId);
        student.UserId = userId;
        await admin.SaveChangesAsync();
    }

    // Creates one guardian owned by userId and links it to every given student
    // (one guardian → many children). Returns the guardian id.
    private async Task<Guid> CreateGuardianForUserAsync(Guid userId, params Guid[] studentIds)
    {
        await using var admin = _pg.CreateAdminContext();
        var guardian = new Guardian
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            FirstName = "Parent",
            LastName = "Account",
            Phone = "+254700000098",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        admin.Guardians.Add(guardian);
        foreach (var studentId in studentIds)
        {
            admin.StudentGuardians.Add(new StudentGuardian
            {
                SchoolId = _pg.SeededSchoolId,
                StudentId = studentId,
                GuardianId = guardian.Id,
                IsPrimaryContact = false,
            });
        }
        await admin.SaveChangesAsync();
        return guardian.Id;
    }

    private async Task<Guid> LinkGuardianToUserAsync(Guid studentId, Guid userId)
    {
        await using var admin = _pg.CreateAdminContext();
        var guardian = new Guardian
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            FirstName = "Parent",
            LastName = "Account",
            Phone = "+254700000099",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        admin.Guardians.Add(guardian);
        admin.StudentGuardians.Add(new StudentGuardian
        {
            SchoolId = _pg.SeededSchoolId,
            StudentId = studentId,
            GuardianId = guardian.Id,
            IsPrimaryContact = true,
        });
        await admin.SaveChangesAsync();
        return guardian.Id;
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

    private async Task CleanupGuardianAsync(Guid guardianId)
    {
        await using var admin = _pg.CreateAdminContext();
        var guardian = await admin.Guardians.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Id == guardianId);
        if (guardian is not null)
        {
            admin.Guardians.Remove(guardian);
            await admin.SaveChangesAsync();
        }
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

    private sealed class Paginated
    {
        public List<Item> Items { get; set; } = [];
        public sealed class Item
        {
            public Guid Id { get; set; }
        }
    }
}
