using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Common.Permissions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.PlatformRoles;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

// Reads/writes against PlatformDbContext (BYPASSRLS). Implements the
// resolution algorithm:  effective = role_perms ∪ user_grants − user_denies.
//
// super_admin is treated as immutable: any attempt to alter its role
// permissions is rejected to prevent locking the platform out of admin.
public sealed class PlatformRolesService : IPlatformRolesService
{
    private const string SuperAdminSlug = "super_admin";

    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IAuditService _audit;

    public PlatformRolesService(PlatformDbContext db, IClock clock, IAuditService audit)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PlatformRoleDto>> ListAsync(CancellationToken ct = default)
    {
        var roles = await _db.PlatformRoles
            .OrderBy(r => r.Name)
            .ToListAsync(ct);

        var perms = await _db.PlatformRolePermissions
            .GroupBy(rp => rp.RoleId)
            .Select(g => new { RoleId = g.Key, Codes = g.Select(rp => rp.PermissionCode).ToList() })
            .ToListAsync(ct);
        var permsByRole = perms.ToDictionary(p => p.RoleId, p => (IReadOnlyList<string>)p.Codes);

        return roles
            .Select(r => new PlatformRoleDto(
                r.Id,
                r.Slug,
                r.Name,
                r.Description,
                r.IsSystem,
                permsByRole.GetValueOrDefault(r.Id, Array.Empty<string>())))
            .ToList();
    }

    public async Task<PlatformRoleDto> CreateRoleAsync(
        CreatePlatformRoleDto request,
        CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new DomainException("invalid_name", "Role name is required.");
        }

        var slug = SlugifyName(name);
        if (string.IsNullOrEmpty(slug))
        {
            throw new DomainException("invalid_name", "Role name must contain alphanumeric characters.");
        }

        var slugTaken = await _db.PlatformRoles.AnyAsync(r => r.Slug == slug, ct);
        if (slugTaken)
        {
            throw new ConflictException($"A platform role with slug '{slug}' already exists.");
        }

        // Validate permissions up-front so we don't half-create a role with a
        // bad permission code.
        var permissions = (request.Permissions ?? Array.Empty<string>()).Distinct().ToList();
        var unknown = permissions.Where(c => !PlatformPermissionRegistry.All.Contains(c)).ToList();
        if (unknown.Count > 0)
        {
            throw new DomainException("unknown_permission",
                $"Unknown permission code(s): {string.Join(", ", unknown)}.");
        }

        var role = new PlatformRole
        {
            Id = Guid.CreateVersion7(),
            Slug = slug,
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsSystem = false,
            CreatedAt = _clock.UtcNow,
        };
        _db.PlatformRoles.Add(role);

        if (permissions.Count > 0)
        {
            _db.PlatformRolePermissions.AddRange(permissions.Select(code => new PlatformRolePermission
            {
                RoleId = role.Id,
                PermissionCode = code,
                CreatedAt = _clock.UtcNow,
            }));
        }

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformRole),
            entityId: role.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform_role.created",
            ct: ct);

        return new PlatformRoleDto(
            role.Id, role.Slug, role.Name, role.Description, role.IsSystem,
            permissions.OrderBy(c => c).ToList());
    }

    public async Task<PlatformRoleDto> UpdateRoleAsync(
        Guid roleId,
        UpdatePlatformRoleDto request,
        CancellationToken ct = default)
    {
        var role = await _db.PlatformRoles.FirstOrDefaultAsync(r => r.Id == roleId, ct)
            ?? throw new NotFoundException("role_not_found", "Platform role not found.");

        if (role.IsSystem)
        {
            throw new ConflictException("System roles cannot be renamed.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            throw new DomainException("invalid_name", "Role name is required.");
        }

        role.Name = name;
        role.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        await _db.SaveChangesAsync(ct);

        var perms = await _db.PlatformRolePermissions
            .Where(rp => rp.RoleId == role.Id)
            .Select(rp => rp.PermissionCode)
            .ToListAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformRole),
            entityId: role.Id.ToString(),
            action: AuditAction.Updated,
            code: "platform_role.updated",
            ct: ct);

        return new PlatformRoleDto(
            role.Id, role.Slug, role.Name, role.Description, role.IsSystem,
            perms.OrderBy(c => c).ToList());
    }

    public async Task DeleteRoleAsync(Guid roleId, CancellationToken ct = default)
    {
        var role = await _db.PlatformRoles.FirstOrDefaultAsync(r => r.Id == roleId, ct)
            ?? throw new NotFoundException("role_not_found", "Platform role not found.");

        if (role.IsSystem)
        {
            throw new ConflictException("System roles cannot be deleted.");
        }

        // Refuse delete while operators still have this role. Operator must
        // reassign them first (or deactivate). Counts include soft-deleted
        // users explicitly excluded because their RoleId is irrelevant to
        // active resolution.
        var assignedCount = await _db.PlatformUsers
            .Where(u => u.RoleId == roleId && u.DeletedAt == null)
            .CountAsync(ct);
        if (assignedCount > 0)
        {
            throw new ConflictException(
                $"Cannot delete this role — {assignedCount} active operator(s) still have it assigned. " +
                "Reassign or deactivate them first.");
        }

        var perms = await _db.PlatformRolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(ct);
        if (perms.Count > 0)
        {
            _db.PlatformRolePermissions.RemoveRange(perms);
        }

        _db.PlatformRoles.Remove(role);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformRole),
            entityId: roleId.ToString(),
            action: AuditAction.Deleted,
            code: "platform_role.deleted",
            ct: ct);
    }

    // Derive a slug from a free-text name. Lowercase, keep alphanumerics, fold
    // anything else into single underscores, trim leading/trailing underscores.
    // Kept deliberately conservative so audit log greps stay clean.
    private static string SlugifyName(string name)
    {
        var chars = name.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '_')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("__"))
        {
            slug = slug.Replace("__", "_");
        }
        return slug.Trim('_');
    }

    public async Task<PlatformRoleDto> UpdateRolePermissionsAsync(
        Guid roleId,
        UpdateRolePermissionsDto request,
        CancellationToken ct = default)
    {
        var role = await _db.PlatformRoles.FirstOrDefaultAsync(r => r.Id == roleId, ct)
            ?? throw new NotFoundException("role_not_found", "Platform role not found.");

        if (role.Slug == SuperAdminSlug)
        {
            throw new ConflictException("super_admin permissions are managed automatically and cannot be edited.");
        }

        var requested = (request.Permissions ?? Array.Empty<string>()).Distinct().ToHashSet();
        var unknown = requested.Where(c => !PlatformPermissionRegistry.All.Contains(c)).ToList();
        if (unknown.Count > 0)
        {
            throw new DomainException("unknown_permission",
                $"Unknown permission code(s): {string.Join(", ", unknown)}.");
        }

        var current = await _db.PlatformRolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(ct);
        var currentSet = current.Select(rp => rp.PermissionCode).ToHashSet();

        var toAdd = requested.Except(currentSet)
            .Select(code => new PlatformRolePermission
            {
                RoleId = roleId,
                PermissionCode = code,
                CreatedAt = _clock.UtcNow
            })
            .ToList();
        var toRemove = current.Where(rp => !requested.Contains(rp.PermissionCode)).ToList();

        if (toAdd.Count > 0)
        {
            _db.PlatformRolePermissions.AddRange(toAdd);
        }
        if (toRemove.Count > 0)
        {
            _db.PlatformRolePermissions.RemoveRange(toRemove);
        }

        if (toAdd.Count > 0 || toRemove.Count > 0)
        {
            await _db.SaveChangesAsync(ct);
        }

        return new PlatformRoleDto(
            role.Id,
            role.Slug,
            role.Name,
            role.Description,
            role.IsSystem,
            requested.OrderBy(c => c).ToList());
    }

    public async Task<PlatformUserPermissionsDto> GetUserPermissionsAsync(
        Guid platformUserId,
        CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == platformUserId && u.DeletedAt == null, ct)
            ?? throw new NotFoundException("platform_user_not_found", "Platform user not found.");

        var role = await _db.PlatformRoles.FirstAsync(r => r.Id == user.RoleId, ct);
        var rolePerms = await _db.PlatformRolePermissions
            .Where(rp => rp.RoleId == role.Id)
            .Select(rp => rp.PermissionCode)
            .ToListAsync(ct);

        var overrides = await _db.PlatformUserPermissionOverrides
            .Where(o => o.PlatformUserId == platformUserId)
            .Select(o => new PlatformUserPermissionOverrideDto(o.PermissionCode, o.IsGrant))
            .ToListAsync(ct);

        var effective = ResolveEffective(role.Slug, rolePerms, overrides);

        return new PlatformUserPermissionsDto(
            user.Id, role.Slug, rolePerms.OrderBy(c => c).ToList(), overrides, effective);
    }

    public async Task<PlatformUserPermissionsDto> UpdateUserOverridesAsync(
        Guid platformUserId,
        UpdateUserPermissionOverridesDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers
            .FirstOrDefaultAsync(u => u.Id == platformUserId && u.DeletedAt == null, ct)
            ?? throw new NotFoundException("platform_user_not_found", "Platform user not found.");

        var role = await _db.PlatformRoles.FirstAsync(r => r.Id == user.RoleId, ct);

        // Overrides on super_admin are nonsensical (role already has everything);
        // we refuse the operation rather than silently no-op so the caller knows.
        if (role.Slug == SuperAdminSlug)
        {
            throw new ConflictException("super_admin already has every permission; overrides have no effect.");
        }

        var requested = request.Overrides ?? Array.Empty<PlatformUserPermissionOverrideDto>();
        var byCode = new Dictionary<string, bool>();
        foreach (var o in requested)
        {
            if (!PlatformPermissionRegistry.All.Contains(o.PermissionCode))
            {
                throw new DomainException("unknown_permission",
                    $"Unknown permission code: {o.PermissionCode}.");
            }
            if (byCode.ContainsKey(o.PermissionCode))
            {
                throw new DomainException("duplicate_override",
                    $"Duplicate override for permission '{o.PermissionCode}'.");
            }
            byCode[o.PermissionCode] = o.IsGrant;
        }

        var existing = await _db.PlatformUserPermissionOverrides
            .Where(o => o.PlatformUserId == platformUserId)
            .ToListAsync(ct);

        // Diff: keep+update existing rows whose IsGrant flipped; remove rows
        // no longer requested; insert rows new to this update.
        var existingByCode = existing.ToDictionary(o => o.PermissionCode);
        foreach (var (code, isGrant) in byCode)
        {
            if (existingByCode.TryGetValue(code, out var row))
            {
                row.IsGrant = isGrant;
            }
            else
            {
                _db.PlatformUserPermissionOverrides.Add(new PlatformUserPermissionOverride
                {
                    Id = Guid.CreateVersion7(),
                    PlatformUserId = platformUserId,
                    PermissionCode = code,
                    IsGrant = isGrant,
                    CreatedAt = _clock.UtcNow,
                    CreatedBy = actingUserId
                });
            }
        }
        foreach (var stale in existing.Where(o => !byCode.ContainsKey(o.PermissionCode)))
        {
            _db.PlatformUserPermissionOverrides.Remove(stale);
        }
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformUser),
            entityId: platformUserId.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform_user.permissions_updated",
            ct: ct);

        return await GetUserPermissionsAsync(platformUserId, ct);
    }

    public async Task<IReadOnlyList<string>> ResolveEffectivePermissionsAsync(
        Guid platformUserId,
        string roleSlug,
        CancellationToken ct = default)
    {
        if (roleSlug == SuperAdminSlug)
        {
            return PlatformPermissionRegistry.All;
        }

        // We have the role slug already (caller resolved it for the JWT), so we
        // only need to look up role permissions by slug rather than re-fetching
        // the role entity.
        var rolePerms = await (
            from rp in _db.PlatformRolePermissions
            join r in _db.PlatformRoles on rp.RoleId equals r.Id
            where r.Slug == roleSlug
            select rp.PermissionCode).ToListAsync(ct);

        var overrides = await _db.PlatformUserPermissionOverrides
            .Where(o => o.PlatformUserId == platformUserId)
            .Select(o => new PlatformUserPermissionOverrideDto(o.PermissionCode, o.IsGrant))
            .ToListAsync(ct);

        return ResolveEffective(roleSlug, rolePerms, overrides);
    }

    // Pure helper — extracted so both GetUserPermissionsAsync (for the UI)
    // and ResolveEffectivePermissionsAsync (for the JWT) compute the same set.
    private static IReadOnlyList<string> ResolveEffective(
        string roleSlug,
        IReadOnlyList<string> rolePerms,
        IReadOnlyList<PlatformUserPermissionOverrideDto> overrides)
    {
        if (roleSlug == SuperAdminSlug)
        {
            return PlatformPermissionRegistry.All;
        }
        var set = rolePerms.ToHashSet();
        foreach (var o in overrides)
        {
            if (o.IsGrant)
            {
                set.Add(o.PermissionCode);
            }
            else
            {
                set.Remove(o.PermissionCode);
            }
        }
        return set.OrderBy(c => c).ToList();
    }
}
