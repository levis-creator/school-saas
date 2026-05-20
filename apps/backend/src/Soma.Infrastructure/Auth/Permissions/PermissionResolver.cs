using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Entities;

namespace Soma.Infrastructure.Auth.Permissions;

public sealed class PermissionResolver : IPermissionResolver
{
    private readonly SomaDbContext _db;
    private readonly IFeatureOverrideProvider _overrides;

    public PermissionResolver(SomaDbContext db, IFeatureOverrideProvider overrides)
    {
        _db = db;
        _overrides = overrides;
    }

    public async Task<ResolvedPermissions> ResolveAsync(Guid userId, Guid schoolId, CancellationToken ct = default)
    {
        var membership = await LoadActiveMembershipAsync(userId, schoolId, ct);

        var permSet = await LoadRolePermissionsAsync(membership.RoleId, ct);
        await ApplyRoleOverridesAsync(permSet, schoolId, membership.RoleId, ct);
        await ApplyUserOverridesAsync(permSet, schoolId, userId, ct);

        var tierFeatures = await LoadTierFeaturesAsync(schoolId, ct);
        var overrideSnapshot = await _overrides.GetSnapshotAsync(ct);
        var features = ApplyOverrides(tierFeatures, overrideSnapshot, schoolId);

        return new ResolvedPermissions(permSet.OrderBy(s => s).ToArray(), features, membership.Scope);
    }

    // (tier ∪ ForcedOn) − ForcedOff − per-school ForcedOff.
    // ForcedOff (global or per-school) wins over tier and ForcedOn. Returned
    // as a stable, ordered list for deterministic JWT claims.
    private static IReadOnlyList<string> ApplyOverrides(
        IReadOnlyList<string> tierFeatures,
        FeatureOverrideSnapshot snapshot,
        Guid schoolId)
    {
        var set = new HashSet<string>(tierFeatures, StringComparer.Ordinal);
        foreach (var forcedOn in snapshot.ForcedOn)
        {
            set.Add(forcedOn);
        }
        foreach (var forcedOff in snapshot.ForcedOff.Keys)
        {
            set.Remove(forcedOff);
        }
        if (snapshot.ForcedOffPerSchool.TryGetValue(schoolId, out var perSchool))
        {
            foreach (var code in perSchool.Keys)
            {
                set.Remove(code);
            }
        }
        return set.OrderBy(s => s, StringComparer.Ordinal).ToArray();
    }

    private async Task<MembershipRow> LoadActiveMembershipAsync(Guid userId, Guid schoolId, CancellationToken ct) =>
        await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .Where(m => m.UserId == userId
                        && m.SchoolId == schoolId
                        && m.Status == SchoolMembershipStatus.Active
                        && m.DeletedAt == null)
            .Select(m => new MembershipRow(m.RoleId, m.Scope))
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("No active membership for user/school.");

    private async Task<HashSet<string>> LoadRolePermissionsAsync(Guid roleId, CancellationToken ct)
    {
        var codes = await _db.RolePermissions
            .IgnoreQueryFilters()
            .Where(rp => rp.RoleId == roleId)
            .Join(_db.Permissions, rp => rp.PermissionId, p => p.Id, (_, p) => p.Code)
            .ToListAsync(ct);
        return new HashSet<string>(codes);
    }

    private async Task ApplyRoleOverridesAsync(HashSet<string> permSet, Guid schoolId, Guid roleId, CancellationToken ct)
    {
        var overrides = await _db.SchoolRoleOverrides
            .IgnoreQueryFilters()
            .Where(o => o.SchoolId == schoolId && o.RoleId == roleId)
            .Join(_db.Permissions, o => o.PermissionId, p => p.Id, (o, p) => new OverrideRow(p.Code, o.Granted))
            .ToListAsync(ct);
        ApplyOverrides(permSet, overrides);
    }

    private async Task ApplyUserOverridesAsync(HashSet<string> permSet, Guid schoolId, Guid userId, CancellationToken ct)
    {
        var overrides = await _db.UserPermissionOverrides
            .IgnoreQueryFilters()
            .Where(o => o.SchoolId == schoolId && o.UserId == userId)
            .Join(_db.Permissions, o => o.PermissionId, p => p.Id, (o, p) => new OverrideRow(p.Code, o.Granted))
            .ToListAsync(ct);
        ApplyOverrides(permSet, overrides);
    }

    private static void ApplyOverrides(HashSet<string> permSet, List<OverrideRow> overrides)
    {
        foreach (var o in overrides)
        {
            if (o.Granted)
            {
                permSet.Add(o.Code);
            }
            else
            {
                permSet.Remove(o.Code);
            }
        }
    }

    private async Task<IReadOnlyList<string>> LoadTierFeaturesAsync(Guid schoolId, CancellationToken ct) =>
        await _db.SchoolSubscriptions
            .IgnoreQueryFilters()
            .Where(s => s.SchoolId == schoolId)
            .OrderByDescending(s => s.StartedAt)
            .Join(_db.SubscriptionTiers, s => s.TierId, t => t.Id, (_, t) => t.Features)
            .FirstOrDefaultAsync(ct)
            ?? new List<string>();

    private sealed record MembershipRow(Guid RoleId, string? Scope);
    private sealed record OverrideRow(string Code, bool Granted);
}
