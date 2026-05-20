using Microsoft.EntityFrameworkCore;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Configurations;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Infrastructure.Persistence;

// PlatformDbContext connects as the platform Postgres role which has BYPASSRLS
// and does not apply the tenant query filter. Used by:
//   - Platform admin endpoints (super admin operations)
//   - Cross-tenant flows (school registration before tenant resolution)
//   - Impersonation audit-log writes (need to write to a tenant table without
//     a current school in scope)
public class PlatformDbContext : DbContext
{
    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options)
    {
    }

    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();
    public DbSet<PlatformRole> PlatformRoles => Set<PlatformRole>();
    public DbSet<PlatformRolePermission> PlatformRolePermissions => Set<PlatformRolePermission>();
    public DbSet<PlatformUserPermissionOverride> PlatformUserPermissionOverrides => Set<PlatformUserPermissionOverride>();

    public DbSet<School> Schools => Set<School>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<SchoolMembership> SchoolMemberships => Set<SchoolMembership>();
    public DbSet<SubscriptionTier> SubscriptionTiers => Set<SubscriptionTier>();
    public DbSet<SchoolSubscription> SchoolSubscriptions => Set<SchoolSubscription>();

    // Platform-owned (not tenant-scoped) — managed by the content_manager role.
    public DbSet<SystemAnnouncement> SystemAnnouncements => Set<SystemAnnouncement>();

    // Global feature kill switch / force-on rows. One row per code in
    // SomaFeatureRegistry.All, kept in sync at startup by FeatureOverrideCatalogSync.
    public DbSet<FeatureOverride> FeatureOverrides => Set<FeatureOverride>();

    // Per-school feature disables. Sparse — only schools with an active override
    // have a row. Loaded by the feature-override provider into the snapshot.
    public DbSet<SchoolFeatureOverride> SchoolFeatureOverrides => Set<SchoolFeatureOverride>();

    // Modules whose tables platform operations need to read/write across tenants.
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<BillingInvoice> BillingInvoices => Set<BillingInvoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchoolConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditLog).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Student).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SystemAnnouncement).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingInvoice).Assembly);
    }
}
