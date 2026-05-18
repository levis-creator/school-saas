using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Persistence.Seeders;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.IntegrationTests;

public sealed class SeederTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _pg;

    public SeederTests(PostgresFixture pg)
    {
        _pg = pg;
    }

    [Fact]
    public async Task Seeder_populates_schema_and_is_idempotent()
    {
        // Migrations target SomaDbContext; the seeder runs against PlatformDbContext
        // (BYPASSRLS) so tenant-scoped inserts succeed without an active tenant.
        await using (var migrationsDb = CreateMigrationsContext())
        {
            await migrationsDb.Database.MigrateAsync();
        }

        await using var db = CreatePlatformContext();
        var seeder = CreateSeeder(db);
        await seeder.SeedAsync();
        await seeder.SeedAsync(); // idempotency: second run is a no-op

        Assert.Equal(SomaPermissionRegistry.All.Count, await db.Permissions.CountAsync());
        Assert.Equal(10, await db.Roles.CountAsync(r => r.SchoolId == null && r.IsSystem));
        Assert.Equal(3, await db.SubscriptionTiers.CountAsync());

        var pro = await db.SubscriptionTiers.SingleAsync(t => t.Slug == "pro");
        Assert.Contains(SomaFeatures.Analytics, pro.Features);
        Assert.Equal(10_000m, pro.MonthlyPriceKes);

        var starter = await db.SubscriptionTiers.SingleAsync(t => t.Slug == "starter");
        Assert.DoesNotContain(SomaFeatures.Analytics, starter.Features);
        Assert.Equal(2_500m, starter.MonthlyPriceKes);

        Assert.Equal(5, await db.Set<PlatformRole>().CountAsync());
        Assert.Equal(1, await db.Set<PlatformUser>().CountAsync(u => u.Email == "admin@soma.local"));

        Assert.Equal(1, await db.Schools.CountAsync(s => s.Subdomain == "kilimani"));
        // PlatformDbContext has no tenant query filter, so SchoolMemberships
        // doesn't need IgnoreQueryFilters() here — but we keep the assertion
        // unscoped.
        Assert.Equal(1, await db.SchoolMemberships.CountAsync());

        var ownerRole = await db.Roles.SingleAsync(r => r.Slug == "school_owner");
        var ownerRolePermissionCount = await db.RolePermissions.CountAsync(rp => rp.RoleId == ownerRole.Id);
        Assert.Equal(SomaPermissionRegistry.All.Count, ownerRolePermissionCount);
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
        new SystemSeederOptions { SeedDevTenant = true },
        new PasswordHasher<User>(),
        new PasswordHasher<PlatformUser>());
}
