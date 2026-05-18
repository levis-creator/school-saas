using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Students.Entities;
using Soma.Modules.Timetable.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class TimetableFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public TimetableFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Create_two_non_overlapping_slots_then_list_for_class()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();
        var teacher = Guid.CreateVersion7();

        await client.PostAsJsonAsync("/timetable/slots", new UpsertTimetableSlotDto(
            classId, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0),
            "Math", teacher, "Room 1"));
        await client.PostAsJsonAsync("/timetable/slots", new UpsertTimetableSlotDto(
            classId, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0),
            "English", teacher, "Room 1"));

        var listResp = await client.GetAsync($"/timetable/classes/{classId}");
        listResp.EnsureSuccessStatusCode();
        var slots = (await listResp.Content.ReadFromJsonAsync<List<TimetableSlotDto>>())!;
        Assert.Equal(2, slots.Count);
        Assert.Equal("Math", slots[0].Subject);
        Assert.Equal("English", slots[1].Subject);

        await CleanupClassAsync(classId);
    }

    [Fact]
    public async Task Overlapping_slot_returns_409_conflict()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();

        var first = await client.PostAsJsonAsync("/timetable/slots", new UpsertTimetableSlotDto(
            classId, DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(9, 30),
            "Science", null, null));
        first.EnsureSuccessStatusCode();

        var clash = await client.PostAsJsonAsync("/timetable/slots", new UpsertTimetableSlotDto(
            classId, DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(10, 0),
            "Kiswahili", null, null));
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);

        await CleanupClassAsync(classId);
    }

    [Fact]
    public async Task End_time_before_start_returns_400()
    {
        using var client = await OwnerClient();
        var classId = await SeedClassAsync();

        var bad = await client.PostAsJsonAsync("/timetable/slots", new UpsertTimetableSlotDto(
            classId, DayOfWeek.Wednesday, new TimeOnly(10, 0), new TimeOnly(9, 0),
            "Math", null, null));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        await CleanupClassAsync(classId);
    }

    private async Task<Guid> SeedClassAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var c = new Class
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            Name = $"Tt-{Guid.NewGuid():N}".Substring(0, 20),
            Level = "Grade 5",
            AcademicYear = "2026",
        };
        admin.Classes.Add(c);
        await admin.SaveChangesAsync();
        return c.Id;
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

    private async Task CleanupClassAsync(Guid classId)
    {
        await using var admin = _pg.CreateAdminContext();
        var slots = await admin.TimetableSlots.IgnoreQueryFilters()
            .Where(s => s.ClassId == classId).ToListAsync();
        admin.TimetableSlots.RemoveRange(slots);
        var cls = await admin.Classes.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == classId);
        if (cls is not null)
        {
            admin.Classes.Remove(cls);
        }
        await admin.SaveChangesAsync();
    }
}
