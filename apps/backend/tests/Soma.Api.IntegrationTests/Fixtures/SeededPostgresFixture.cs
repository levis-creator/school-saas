using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Persistence.Interceptors;
using Soma.Infrastructure.Persistence.Seeders;
using Soma.Modules.Identity.Entities;
using Testcontainers.PostgreSql;

namespace Soma.Api.IntegrationTests.Fixtures;

// Self-contained Postgres for tests: spins up a real container, applies all
// migrations (including RLS), seeds the system catalog, then creates a
// non-superuser soma_app role that is *subject* to RLS so we can verify the
// final guard at the database layer.
public sealed class SeededPostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:15")
        .WithDatabase("soma")
        .WithUsername("soma_admin")
        .WithPassword("soma_admin_pw")
        .Build();

    public string AdminConnectionString => _container.GetConnectionString();

    public string AppConnectionString => BuildConnectionString("soma_app", "soma_app_pw");

    public Guid SeededSchoolId { get; private set; }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        // Process-wide env vars so Program.cs's WebApplication.CreateBuilder
        // picks up the Testcontainers connection strings before any service
        // registration reads IConfiguration. ConfigureAppConfiguration on the
        // WebApplicationFactory runs too late for AddSomaPersistence.
        Environment.SetEnvironmentVariable("ConnectionStrings__Soma", AppConnectionString);
        Environment.SetEnvironmentVariable("ConnectionStrings__SomaPlatform", AdminConnectionString);
        Environment.SetEnvironmentVariable("ConnectionStrings__SomaMigrations", AdminConnectionString);
        Environment.SetEnvironmentVariable("Tenancy__BaseDomain", "lvh.me");

        // Migrations run on a SomaDbContext (the migrations assembly target), but
        // seeding uses PlatformDbContext (BYPASSRLS) so tenant-scoped inserts
        // succeed without an active tenant session.
        await using (var migrationsDb = new SomaDbContext(BuildOptions(AdminConnectionString)))
        {
            await migrationsDb.Database.MigrateAsync();
        }

        await using (var platformDb = new PlatformDbContext(BuildPlatformOptions(AdminConnectionString)))
        {
            var seeder = new SystemSeeder(
                platformDb,
                NullLogger<SystemSeeder>.Instance,
                new SystemSeederOptions { SeedDevTenant = true },
                new PasswordHasher<User>(),
                new PasswordHasher<PlatformUser>());
            await seeder.SeedAsync();

            SeededSchoolId = await platformDb.Schools
                .Where(s => s.Subdomain == "kilimani")
                .Select(s => s.Id)
                .FirstAsync();
        }

        await EnsureAppRoleAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await _container.DisposeAsync();
        }
        catch
        {
            // best-effort cleanup
        }
    }

    // Admin connection, no current school — used for setup / seeding / cleanup.
    public SomaDbContext CreateAdminContext() => new(BuildOptions(AdminConnectionString));

    // Admin connection (BYPASSRLS) with a tenant in scope — tests the EF query
    // filter in isolation, without RLS interference.
    public SomaDbContext CreateAdminContextFor(Guid schoolId) =>
        new(BuildOptions(AdminConnectionString), new TestCurrentSchool(schoolId));

    // App connection (RLS subject) with a tenant in scope AND the session-var
    // interceptor wired — tests EF filter + RLS together (the production setup).
    public SomaDbContext CreateAppContextFor(Guid schoolId)
    {
        var currentSchool = new TestCurrentSchool(schoolId);
        var interceptor = new TenantSessionInterceptor(currentSchool);
        var opts = new DbContextOptionsBuilder<SomaDbContext>()
            .UseNpgsql(AppConnectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .AddInterceptors(interceptor)
            .Options;
        return new SomaDbContext(opts, currentSchool);
    }

    private static DbContextOptions<SomaDbContext> BuildOptions(string connectionString) =>
        new DbContextOptionsBuilder<SomaDbContext>()
            .UseNpgsql(connectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .Options;

    private static DbContextOptions<PlatformDbContext> BuildPlatformOptions(string connectionString) =>
        new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(connectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .Options;

    private string BuildConnectionString(string user, string password)
    {
        var b = new NpgsqlConnectionStringBuilder(AdminConnectionString)
        {
            Username = user,
            Password = password,
        };
        return b.ConnectionString;
    }

    private async Task EnsureAppRoleAsync()
    {
        await using var conn = new NpgsqlConnection(AdminConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'soma_app') THEN
        CREATE ROLE soma_app WITH LOGIN PASSWORD 'soma_app_pw' NOINHERIT;
    END IF;
END
$$;
GRANT CONNECT ON DATABASE soma TO soma_app;
GRANT USAGE ON SCHEMA public TO soma_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO soma_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO soma_app;
";
        await cmd.ExecuteNonQueryAsync();
    }
}
