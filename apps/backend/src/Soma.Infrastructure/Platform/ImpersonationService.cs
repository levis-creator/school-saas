using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Mints a 15-min school-scheme JWT for a target school user, embedding the
// originating platform user as `impersonated_by`. Per §6 the token is
// non-refreshable — we deliberately do NOT issue a refresh token — so the
// session naturally lapses without operator intervention.
//
// Permission resolution is done directly against PlatformDbContext (BYPASSRLS)
// because the impersonation endpoint runs without a tenant in session — the
// regular IPermissionResolver uses SomaDbContext on the soma_app role, which
// RLS would lock out.
public sealed class ImpersonationService : IImpersonationService
{
    private readonly PlatformDbContext _platformDb;
    private readonly IJwtIssuer _jwt;
    private readonly IClock _clock;

    public ImpersonationService(PlatformDbContext platformDb, IJwtIssuer jwt, IClock clock)
    {
        _platformDb = platformDb;
        _jwt = jwt;
        _clock = clock;
    }

    public async Task<ImpersonationTokenDto> StartAsync(StartImpersonationDto request, Guid platformUserId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new DomainException("missing_reason", "Impersonation requires a stated reason for the audit trail.");
        }

        var school = await _platformDb.Schools.FirstOrDefaultAsync(s => s.Id == request.SchoolId, ct)
            ?? throw new NotFoundException("school_not_found", "Target school not found.");

        if (school.Status != SchoolStatus.Active)
        {
            throw new DomainException("school_inactive",
                $"Cannot impersonate into a school with status '{school.Status}'.");
        }

        var membership = await _platformDb.SchoolMemberships
            .FirstOrDefaultAsync(m =>
                m.SchoolId == request.SchoolId
                && m.UserId == request.UserId
                && m.Status == SchoolMembershipStatus.Active
                && m.DeletedAt == null, ct)
            ?? throw new NotFoundException("membership_not_found",
                "Target user has no active membership at this school.");

        var role = await _platformDb.Roles.FirstAsync(r => r.Id == membership.RoleId, ct);
        var (permissions, features) = await ResolvePermissionsAndFeaturesAsync(
            request.UserId, request.SchoolId, membership.RoleId, ct);

        var issued = _jwt.IssueImpersonationToken(
            impersonatedUserId: request.UserId,
            schoolId: request.SchoolId,
            roleId: role.Id,
            roleSlug: role.Slug,
            membershipId: membership.Id,
            permissions: permissions,
            features: features,
            platformUserId: platformUserId);

        // Snapshot the platform operator's identity so the trail survives later
        // deactivation/deletion of their PlatformUser row.
        var actor = await _platformDb.PlatformUsers
            .Where(u => u.Id == platformUserId)
            .Select(u => new { u.Email, RoleSlug = _platformDb.PlatformRoles
                .Where(r => r.Id == u.RoleId)
                .Select(r => r.Slug)
                .FirstOrDefault() })
            .FirstOrDefaultAsync(ct);

        _platformDb.AuditLogs.Add(new AuditLog
        {
            Id = Guid.CreateVersion7(),
            SchoolId = request.SchoolId,
            UserId = platformUserId,
            ActorEmail = actor?.Email,
            ActorRole = actor?.RoleSlug,
            Action = AuditAction.BusinessEvent,
            EntityType = "Impersonation",
            EntityId = $"{request.SchoolId}/{request.UserId}",
            Code = "impersonation.started",
            BeforeJson = null,
            AfterJson = $"{{\"reason\":\"{request.Reason.Replace("\"", "\\\"")}\"}}",
            CorrelationId = null,
            CreatedAt = _clock.UtcNow,
        });
        await _platformDb.SaveChangesAsync(ct);

        return new ImpersonationTokenDto(
            AccessToken: issued.Token,
            ExpiresAt: issued.ExpiresAt,
            SchoolId: request.SchoolId,
            UserId: request.UserId,
            PlatformUserId: platformUserId);
    }

    private async Task<(IReadOnlyList<string> Permissions, IReadOnlyList<string> Features)>
        ResolvePermissionsAndFeaturesAsync(Guid userId, Guid schoolId, Guid roleId, CancellationToken ct)
    {
        var permCodes = await _platformDb.Set<RolePermission>()
            .Where(rp => rp.RoleId == roleId)
            .Join(_platformDb.Set<Permission>(), rp => rp.PermissionId, p => p.Id, (_, p) => p.Code)
            .ToListAsync(ct);
        var permSet = new HashSet<string>(permCodes);

        var roleOverrides = await _platformDb.Set<SchoolRoleOverride>()
            .Where(o => o.SchoolId == schoolId && o.RoleId == roleId)
            .Join(_platformDb.Set<Permission>(), o => o.PermissionId, p => p.Id,
                (o, p) => new { p.Code, o.Granted })
            .ToListAsync(ct);
        foreach (var o in roleOverrides)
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

        var userOverrides = await _platformDb.Set<UserPermissionOverride>()
            .Where(o => o.SchoolId == schoolId && o.UserId == userId)
            .Join(_platformDb.Set<Permission>(), o => o.PermissionId, p => p.Id,
                (o, p) => new { p.Code, o.Granted })
            .ToListAsync(ct);
        foreach (var o in userOverrides)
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

        var features = await _platformDb.SchoolSubscriptions
            .Where(s => s.SchoolId == schoolId)
            .OrderByDescending(s => s.StartedAt)
            .Join(_platformDb.SubscriptionTiers, s => s.TierId, t => t.Id, (_, t) => t.Features)
            .FirstOrDefaultAsync(ct) ?? new List<string>();

        return (permSet.OrderBy(s => s).ToArray(), features);
    }
}
