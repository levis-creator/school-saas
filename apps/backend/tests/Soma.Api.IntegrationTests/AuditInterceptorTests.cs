using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Persistence.Interceptors;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class AuditInterceptorTests
{
    private readonly SeededPostgresFixture _pg;

    public AuditInterceptorTests(SeededPostgresFixture pg, SomaWebFactory factory, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _pg = pg;
    }

    [Fact]
    public async Task Audit_interceptor_stamps_created_at_and_created_by_on_insert()
    {
        var actingUserId = Guid.CreateVersion7();
        var schoolId = _pg.SeededSchoolId;

        await using var ctx = CreateContext(schoolId, actingUserId);

        var membership = new SchoolMembership
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            UserId = await SeedAdditionalUserAsync(),
            RoleId = await GetSchoolOwnerRoleIdAsync(),
            Status = SchoolMembershipStatus.Active,
        };
        ctx.SchoolMemberships.Add(membership);
        await ctx.SaveChangesAsync();

        await using var verify = _pg.CreateAdminContext();
        var stored = await verify.SchoolMemberships.IgnoreQueryFilters().FirstAsync(m => m.Id == membership.Id);
        try
        {
            Assert.NotEqual(default, stored.CreatedAt);
            Assert.Equal(actingUserId, stored.CreatedBy);
        }
        finally
        {
            verify.SchoolMemberships.Remove(stored);
            await verify.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Soft_delete_interceptor_converts_remove_to_modified_with_deleted_at()
    {
        var actingUserId = Guid.CreateVersion7();
        var schoolId = _pg.SeededSchoolId;
        var userId = await SeedAdditionalUserAsync();
        var roleId = await GetSchoolOwnerRoleIdAsync();

        Guid membershipId;
        await using (var ctx = CreateContext(schoolId, actingUserId))
        {
            var m = new SchoolMembership
            {
                Id = Guid.CreateVersion7(),
                SchoolId = schoolId,
                UserId = userId,
                RoleId = roleId,
                Status = SchoolMembershipStatus.Active,
            };
            ctx.SchoolMemberships.Add(m);
            await ctx.SaveChangesAsync();
            membershipId = m.Id;
        }

        await using (var ctx = CreateContext(schoolId, actingUserId))
        {
            var m = await ctx.SchoolMemberships.FirstAsync(x => x.Id == membershipId);
            ctx.SchoolMemberships.Remove(m);
            await ctx.SaveChangesAsync();
        }

        await using var verify = _pg.CreateAdminContext();
        var stored = await verify.SchoolMemberships
            .IgnoreQueryFilters()
            .FirstAsync(m => m.Id == membershipId);
        try
        {
            Assert.NotNull(stored.DeletedAt);
            Assert.Equal(actingUserId, stored.DeletedBy);
        }
        finally
        {
            verify.SchoolMemberships.Remove(stored);
            await verify.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Audit_log_interceptor_writes_audit_row_for_each_tenant_scoped_mutation()
    {
        var actingUserId = Guid.CreateVersion7();
        var schoolId = _pg.SeededSchoolId;

        Guid membershipId;
        await using (var ctx = CreateContext(schoolId, actingUserId))
        {
            var m = new SchoolMembership
            {
                Id = Guid.CreateVersion7(),
                SchoolId = schoolId,
                UserId = await SeedAdditionalUserAsync(),
                RoleId = await GetSchoolOwnerRoleIdAsync(),
                Status = SchoolMembershipStatus.Active,
            };
            ctx.SchoolMemberships.Add(m);
            await ctx.SaveChangesAsync();
            membershipId = m.Id;
        }

        await using var verify = _pg.CreateAdminContext();
        var logs = await verify.AuditLogs
            .IgnoreQueryFilters()
            .Where(a => a.EntityType == nameof(SchoolMembership) && a.EntityId == membershipId.ToString())
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();
        try
        {
            Assert.Contains(logs, l => l.Action == AuditAction.Created);
            Assert.All(logs, l => Assert.Equal(schoolId, l.SchoolId));
            Assert.All(logs, l => Assert.Equal(actingUserId, l.UserId));
        }
        finally
        {
            var stored = await verify.SchoolMemberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == membershipId);
            if (stored is not null)
            {
                verify.SchoolMemberships.Remove(stored);
            }
            verify.AuditLogs.RemoveRange(logs);
            await verify.SaveChangesAsync();
        }
    }

    private async Task<Guid> SeedAdditionalUserAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = $"audit-test-{Guid.NewGuid():N}@local",
            FirstName = "Audit",
            LastName = "Test",
            PasswordHash = "x",
            Status = UserStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        admin.Users.Add(user);
        await admin.SaveChangesAsync();
        return user.Id;
    }

    private async Task<Guid> GetSchoolOwnerRoleIdAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        return await admin.Roles
            .IgnoreQueryFilters()
            .Where(r => r.Slug == "school_owner" && r.SchoolId == null)
            .Select(r => r.Id)
            .FirstAsync();
    }

    private SomaDbContext CreateContext(Guid schoolId, Guid actingUserId)
    {
        var currentSchool = new TestCurrentSchool(schoolId);
        var currentUser = new StaticCurrentUser(actingUserId);
        var clock = new SystemClock();
        var http = new HttpContextAccessor();
        var auditInterceptor = new AuditInterceptor(currentUser, clock);
        var softDeleteInterceptor = new SoftDeleteInterceptor(currentUser, clock);
        var auditLogInterceptor = new AuditLogInterceptor(currentSchool, currentUser, clock, http);

        var opts = new DbContextOptionsBuilder<SomaDbContext>()
            .UseNpgsql(_pg.AdminConnectionString, npg => npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .AddInterceptors(auditInterceptor, softDeleteInterceptor, auditLogInterceptor)
            .Options;
        return new SomaDbContext(opts, currentSchool);
    }

    private sealed class StaticCurrentUser : ICurrentUser
    {
        public StaticCurrentUser(Guid id) { Id = id; }
        public Guid Id { get; }
        public string? Email => null;
        public string? RoleSlug => null;
        public bool IsAuthenticated => true;
        public IReadOnlyList<string> Permissions => [];
        public IReadOnlyList<string> Features => [];
    }
}
