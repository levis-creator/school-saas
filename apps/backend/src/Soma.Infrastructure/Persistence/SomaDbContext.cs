using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Modules.Academics.Entities;
using Soma.Modules.Attendance.Entities;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Communications.Entities;
using Soma.Modules.Fees.Entities;
using Soma.Modules.Identity.Configurations;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Students.Entities;
using Soma.Modules.Timetable.Entities;

namespace Soma.Infrastructure.Persistence;

public class SomaDbContext : DbContext
{
    private readonly ICurrentSchool? _currentSchool;

    public SomaDbContext(DbContextOptions<SomaDbContext> options) : base(options)
    {
    }

    public SomaDbContext(DbContextOptions<SomaDbContext> options, ICurrentSchool currentSchool) : base(options)
    {
        _currentSchool = currentSchool;
    }

    public DbSet<School> Schools => Set<School>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<SchoolMembership> SchoolMemberships => Set<SchoolMembership>();
    public DbSet<SubscriptionTier> SubscriptionTiers => Set<SubscriptionTier>();
    public DbSet<SchoolSubscription> SchoolSubscriptions => Set<SchoolSubscription>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SchoolRoleOverride> SchoolRoleOverrides => Set<SchoolRoleOverride>();
    public DbSet<UserPermissionOverride> UserPermissionOverrides => Set<UserPermissionOverride>();
    public DbSet<PlatformRolePermission> PlatformRolePermissions => Set<PlatformRolePermission>();
    public DbSet<PlatformUserPermissionOverride> PlatformUserPermissionOverrides => Set<PlatformUserPermissionOverride>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Student> Students => Set<Student>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<StudentGuardian> StudentGuardians => Set<StudentGuardian>();
    public DbSet<Class> Classes => Set<Class>();

    public DbSet<FeeStructure> FeeStructures => Set<FeeStructure>();
    public DbSet<FeeStructureItem> FeeStructureItems => Set<FeeStructureItem>();
    public DbSet<FeeAssignment> FeeAssignments => Set<FeeAssignment>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<MpesaCheckoutRequest> MpesaCheckoutRequests => Set<MpesaCheckoutRequest>();

    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Mark> Marks => Set<Mark>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<TimetableSlot> TimetableSlots => Set<TimetableSlot>();
    public DbSet<SmsMessage> SmsMessages => Set<SmsMessage>();

    public DbSet<BillingInvoice> BillingInvoices => Set<BillingInvoice>();

    // Platform-owned (not tenant-scoped) — managed by the content_manager role.
    // Mirrored on PlatformDbContext for cross-tenant reads with BYPASSRLS.
    public DbSet<SystemAnnouncement> SystemAnnouncements => Set<SystemAnnouncement>();

    // Global feature kill switch / force-on rows. Read at login by the
    // PermissionResolver (via IFeatureOverrideProvider) and at request time by
    // the feature handler to support instant kill propagation.
    public DbSet<FeatureOverride> FeatureOverrides => Set<FeatureOverride>();

    // Per-school feature disables (sparse). Mirrored on PlatformDbContext —
    // listed here so migrations include the table.
    public DbSet<SchoolFeatureOverride> SchoolFeatureOverrides => Set<SchoolFeatureOverride>();

    // Surfaces the current resolved school ID — Guid.Empty when no tenant is in scope
    // (fail-closed: no row will match the tenant filter, so cross-tenant requests get nothing).
    public Guid CurrentSchoolId => _currentSchool is { IsResolved: true } ? _currentSchool.Id : Guid.Empty;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SchoolConfiguration).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditLog).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Student).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FeeStructure).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Exam).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AttendanceRecord).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TimetableSlot).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SmsMessage).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingInvoice).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SystemAnnouncement).Assembly);
        ApplyDomainFilters(modelBuilder);
    }

    private void ApplyDomainFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clr = entityType.ClrType;
            var isTenantScoped = typeof(ITenantScoped).IsAssignableFrom(clr);
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clr);
            if (!isTenantScoped && !isSoftDeletable)
            {
                continue;
            }

            var param = Expression.Parameter(clr, "e");
            Expression? body = null;

            if (isTenantScoped)
            {
                var schoolIdProp = Expression.Property(param, nameof(ITenantScoped.SchoolId));
                var currentId = Expression.Property(Expression.Constant(this), nameof(CurrentSchoolId));
                body = Expression.Equal(schoolIdProp, currentId);
            }

            if (isSoftDeletable)
            {
                var deletedAtProp = Expression.Property(param, nameof(ISoftDeletable.DeletedAt));
                var nullExpr = Expression.Constant(null, typeof(DateTimeOffset?));
                var notDeleted = Expression.Equal(deletedAtProp, nullExpr);
                body = body is null ? notDeleted : Expression.AndAlso(body, notDeleted);
            }

            var lambda = Expression.Lambda(body!, param);
            modelBuilder.Entity(clr).HasQueryFilter(lambda);
        }
    }
}
