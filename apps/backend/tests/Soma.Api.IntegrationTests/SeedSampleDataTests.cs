using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Persistence.Seeders;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Api.IntegrationTests;

// Exercises the dev SAMPLE-data path (SeedDevSampleData = true), which the
// other fixtures deliberately leave off. Its own PostgresFixture instance =
// an isolated container, so the extra demo memberships/students don't perturb
// SeederTests' "single membership" assertion.
public sealed class SeedSampleDataTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _pg;

    public SeedSampleDataTests(PostgresFixture pg) => _pg = pg;

    [Fact]
    public async Task Sample_data_links_student_to_own_record_and_parent_via_guardian()
    {
        await using (var migrationsDb = CreateMigrationsContext())
        {
            await migrationsDb.Database.MigrateAsync();
        }

        await using var db = CreatePlatformContext();
        var seeder = CreateSeeder(db);
        await seeder.SeedAsync();
        await seeder.SeedAsync(); // idempotency: links + guardian aren't duplicated

        var school = await db.Schools.SingleAsync(s => s.Subdomain == "kilimani");

        // student@ login is linked to ADM-001 → drives students.read.own.
        var studentUser = await db.Users.SingleAsync(u => u.Email == "student@kilimani.local");
        var adm001 = await db.Students.IgnoreQueryFilters()
            .SingleAsync(s => s.SchoolId == school.Id && s.AdmissionNumber == "ADM-001");
        Assert.Equal(studentUser.Id, adm001.UserId);
        Assert.NotNull(adm001.CurrentClassId); // linked record is in a class

        // parent@ login owns a guardian who guards ADM-001 + ADM-002 → drives
        // students.read.children.
        var parentUser = await db.Users.SingleAsync(u => u.Email == "parent@kilimani.local");
        var guardian = await db.Set<Guardian>().IgnoreQueryFilters()
            .SingleAsync(g => g.SchoolId == school.Id && g.UserId == parentUser.Id);

        var adm002 = await db.Students.IgnoreQueryFilters()
            .SingleAsync(s => s.SchoolId == school.Id && s.AdmissionNumber == "ADM-002");
        var links = await db.Set<StudentGuardian>().IgnoreQueryFilters()
            .Where(sg => sg.GuardianId == guardian.Id)
            .ToListAsync();
        Assert.Equal(2, links.Count);
        Assert.Contains(links, l => l.StudentId == adm001.Id && l.IsPrimaryContact);
        Assert.Contains(links, l => l.StudentId == adm002.Id);

        // Idempotent across the double-seed: one guardian, two links, six students.
        Assert.Equal(1, await db.Set<Guardian>().IgnoreQueryFilters().CountAsync(g => g.SchoolId == school.Id));
        Assert.Equal(2, await db.Set<StudentGuardian>().IgnoreQueryFilters().CountAsync());
        Assert.Equal(6, await db.Students.IgnoreQueryFilters().CountAsync(s => s.SchoolId == school.Id));
    }

    private PlatformDbContext CreatePlatformContext()
    {
        var opts = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(_pg.ConnectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .Options;
        return new PlatformDbContext(opts);
    }

    private SomaDbContext CreateMigrationsContext()
    {
        var opts = new DbContextOptionsBuilder<SomaDbContext>()
            .UseNpgsql(_pg.ConnectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .Options;
        return new SomaDbContext(opts);
    }

    private static SystemSeeder CreateSeeder(PlatformDbContext db) => new(
        db,
        NullLogger<SystemSeeder>.Instance,
        new SystemSeederOptions { SeedDevTenant = true, SeedDevSampleData = true },
        new PasswordHasher<User>(),
        new PasswordHasher<PlatformUser>());
}
