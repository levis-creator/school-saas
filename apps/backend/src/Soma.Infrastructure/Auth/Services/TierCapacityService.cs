using Microsoft.EntityFrameworkCore;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;
using Soma.Modules.Students.Entities;

namespace Soma.Infrastructure.Auth.Services;

// Runs against PlatformDbContext (BYPASSRLS) so it works without a tenant
// scope on the request — capacity checks fire from invitation-acceptance and
// public student onboarding flows that may not have set the tenant filter yet.
public sealed class TierCapacityService : ITierCapacityService
{
    // Roles that consume a seat. Anything else (parent, student) is excluded
    // so a school's paying staff count isn't inflated by parent/student logins.
    // Held by *slug* because role IDs aren't stable across environments and the
    // seeded system roles use these slugs consistently.
    private static readonly HashSet<string> NonStaffRoleSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "parent",
        "student",
    };

    private readonly PlatformDbContext _db;

    public TierCapacityService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task EnsureCanAddStudentAsync(Guid schoolId, CancellationToken ct = default)
    {
        var tier = await LoadActiveTierAsync(schoolId, ct);
        if (tier?.MaxStudents is not int limit)
        {
            return;
        }

        var current = await _db.Set<Student>()
            .IgnoreQueryFilters()
            .CountAsync(s => s.SchoolId == schoolId
                && s.Status == StudentStatus.Active
                && s.DeletedAt == null, ct);

        if (current >= limit)
        {
            throw new TierCapacityExceededException(
                capacityType: "students",
                currentCount: current,
                limit: limit,
                tierSlug: tier.Slug,
                tierName: tier.Name,
                message: $"This school is on the '{tier.Name}' tier (cap: {limit} students) and currently has {current}. Upgrade the tier or deactivate a student first.");
        }
    }

    public Task EnsureCanAddStaffForRoleAsync(Guid schoolId, string roleSlug, CancellationToken ct = default)
    {
        if (NonStaffRoleSlugs.Contains(roleSlug))
        {
            return Task.CompletedTask;
        }
        return EnsureCanAddStaffAsync(schoolId, ct);
    }

    public async Task EnsureCanAddStaffAsync(Guid schoolId, CancellationToken ct = default)
    {
        var tier = await LoadActiveTierAsync(schoolId, ct);
        if (tier?.MaxStaff is not int limit)
        {
            return;
        }

        // Resolve the non-staff role IDs up front. There are only a handful of
        // system roles per school, so this is a cheap pair of queries.
        var nonStaffRoleIds = await _db.Set<Role>()
            .IgnoreQueryFilters()
            .Where(r => r.SchoolId == null && NonStaffRoleSlugs.Contains(r.Slug))
            .Select(r => r.Id)
            .ToListAsync(ct);

        var current = await _db.Set<SchoolMembership>()
            .IgnoreQueryFilters()
            .CountAsync(m => m.SchoolId == schoolId
                && m.Status == SchoolMembershipStatus.Active
                && m.DeletedAt == null
                && !nonStaffRoleIds.Contains(m.RoleId), ct);

        if (current >= limit)
        {
            throw new TierCapacityExceededException(
                capacityType: "staff",
                currentCount: current,
                limit: limit,
                tierSlug: tier.Slug,
                tierName: tier.Name,
                message: $"This school is on the '{tier.Name}' tier (cap: {limit} staff) and currently has {current}. Upgrade the tier or deactivate a staff member first.");
        }
    }

    // Returns the SubscriptionTier of the school's most recent non-cancelled
    // subscription. Null when the school has no live subscription — capacity
    // checks no-op in that case (matches the request-time tier resolver
    // upstream, which defaults to 'starter' for display only).
    private async Task<SubscriptionTier?> LoadActiveTierAsync(Guid schoolId, CancellationToken ct) =>
        await _db.SchoolSubscriptions
            .Where(s => s.SchoolId == schoolId && s.Status != SubscriptionStatus.Cancelled)
            .OrderByDescending(s => s.StartedAt)
            .Join(_db.SubscriptionTiers,
                s => s.TierId,
                t => t.Id,
                (_, t) => t)
            .FirstOrDefaultAsync(ct);
}
