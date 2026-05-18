using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;

namespace Soma.Infrastructure.Audit;

// Reads from PlatformDbContext (BYPASSRLS) so the query crosses every tenant
// without needing per-school session vars. Joins to Schools (always) and Users
// + PlatformUsers (where applicable) so the platform-admin UI surfaces
// human-readable identifiers instead of opaque UUIDs.
public sealed class PlatformAuditService : IPlatformAuditService
{
    private readonly PlatformDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _http;

    public PlatformAuditService(
        PlatformDbContext db,
        ICurrentUser currentUser,
        IClock clock,
        IHttpContextAccessor http)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
        _http = http;
    }

    public async Task LogAsync(
        string entityType,
        string entityId,
        AuditAction action,
        string? code,
        Guid? schoolId = null,
        string? beforeJson = null,
        string? afterJson = null,
        CancellationToken ct = default)
    {
        // Resolve the actor from the platform JWT (sub claim). The Email
        // claim isn't issued today, so we look up the platform_users row by
        // id for the snapshot. Tolerate failure — even an actor-less audit
        // row is more useful than dropping the event.
        var actorId = _currentUser.IsAuthenticated ? _currentUser.Id : (Guid?)null;
        string? actorEmail = null;
        string? actorRole = _currentUser.IsAuthenticated ? _currentUser.RoleSlug : null;
        if (actorId is { } id && id != Guid.Empty)
        {
            actorEmail = await _db.PlatformUsers
                .Where(u => u.Id == id)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);
        }

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            UserId = actorId,
            ActorEmail = actorEmail,
            ActorRole = actorRole,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Code = code,
            BeforeJson = beforeJson,
            AfterJson = afterJson,
            CorrelationId = _http.HttpContext?.Items["CorrelationId"]?.ToString(),
            CreatedAt = _clock.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PaginatedResponse<PlatformAuditLogListItemDto>> ListAsync(
        PlatformAuditLogFilterDto filter,
        PaginationDto pagination,
        CancellationToken ct = default)
    {
        // IgnoreQueryFilters across the board: audit entries belong to schools
        // that may have been suspended/closed; we still want to surface them
        // (the platform admin operates above the tenant filter).
        var query = ApplyFilters(_db.AuditLogs.IgnoreQueryFilters(), filter);

        var total = await query.CountAsync(ct);

        // Join to schools (always) + users (when present) for enrichment.
        // PlatformUsers are also valid actors (impersonation audit entries),
        // so we left-join both and prefer school User then fall back to
        // PlatformUser when looking up the email.
        //
        // IgnoreQueryFilters is defensive: audit entries by *soft-deleted*
        // users must still surface their identity, otherwise the trail goes
        // dark the moment someone leaves the org. PlatformDbContext doesn't
        // currently apply a soft-delete filter, but the explicit call guards
        // against a future filter being added.
        // LEFT JOIN on schools — platform-only rows (SchoolId IS NULL) must
        // still surface; with an INNER JOIN they'd silently drop.
        var rows = await (
            from a in query
            join s in _db.Schools.IgnoreQueryFilters() on a.SchoolId equals s.Id into ss
            from s in ss.DefaultIfEmpty()
            from u in _db.Users.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            from pu in _db.PlatformUsers.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            orderby a.CreatedAt descending
            select new PlatformAuditLogListItemDto(
                a.Id,
                a.SchoolId,
                s != null ? s.Subdomain : null,
                a.UserId,
                // Prefer the snapshot (survives user deletion); fall back to a
                // live join for legacy rows written before the snapshot
                // columns existed.
                a.ActorEmail ?? (u != null ? u.Email : (pu != null ? pu.Email : null)),
                a.ActorRole,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Code,
                a.CorrelationId,
                a.CreatedAt))
            .Skip(pagination.Skip)
            .Take(pagination.Take)
            .ToListAsync(ct);

        return new PaginatedResponse<PlatformAuditLogListItemDto>(
            rows, pagination.Page, pagination.Take, total);
    }

    public async IAsyncEnumerable<PlatformAuditLogListItemDto> StreamAsync(
        PlatformAuditLogFilterDto filter,
        int maxRows,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var query = ApplyFilters(_db.AuditLogs.IgnoreQueryFilters(), filter);

        var rows = (
            from a in query
            join s in _db.Schools.IgnoreQueryFilters() on a.SchoolId equals s.Id into ss
            from s in ss.DefaultIfEmpty()
            from u in _db.Users.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            from pu in _db.PlatformUsers.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            orderby a.CreatedAt descending
            select new PlatformAuditLogListItemDto(
                a.Id,
                a.SchoolId,
                s != null ? s.Subdomain : null,
                a.UserId,
                a.ActorEmail ?? (u != null ? u.Email : (pu != null ? pu.Email : null)),
                a.ActorRole,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Code,
                a.CorrelationId,
                a.CreatedAt))
            .Take(maxRows)
            .AsAsyncEnumerable();

        await foreach (var row in rows.WithCancellation(ct))
        {
            yield return row;
        }
    }

    // Filter logic shared between paginated list + streaming export.
    private static IQueryable<AuditLog> ApplyFilters(
        IQueryable<AuditLog> query,
        PlatformAuditLogFilterDto filter)
    {
        if (filter.SchoolId is { } sid)
        {
            query = query.Where(a => a.SchoolId == sid);
        }
        if (filter.UserId is { } uid)
        {
            query = query.Where(a => a.UserId == uid);
        }
        if (filter.Action is { } act)
        {
            query = query.Where(a => a.Action == act);
        }
        if (!string.IsNullOrWhiteSpace(filter.EntityType))
        {
            var et = filter.EntityType.Trim();
            query = query.Where(a => a.EntityType == et);
        }
        if (!string.IsNullOrWhiteSpace(filter.Code))
        {
            var pattern = $"%{filter.Code.Trim()}%";
            query = query.Where(a => a.Code != null && EF.Functions.ILike(a.Code, pattern));
        }
        if (filter.From is { } from)
        {
            query = query.Where(a => a.CreatedAt >= from);
        }
        if (filter.To is { } to)
        {
            query = query.Where(a => a.CreatedAt < to);
        }
        return query;
    }

    public async Task<PlatformAuditLogDetailDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        return await (
            from a in _db.AuditLogs.IgnoreQueryFilters().Where(x => x.Id == id)
            join s in _db.Schools.IgnoreQueryFilters() on a.SchoolId equals s.Id into ss
            from s in ss.DefaultIfEmpty()
            from u in _db.Users.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            from pu in _db.PlatformUsers.IgnoreQueryFilters().Where(x => x.Id == a.UserId).DefaultIfEmpty()
            select new PlatformAuditLogDetailDto(
                a.Id,
                a.SchoolId,
                s != null ? s.Subdomain : null,
                a.UserId,
                a.ActorEmail ?? (u != null ? u.Email : (pu != null ? pu.Email : null)),
                a.ActorRole,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.Code,
                a.CorrelationId,
                a.BeforeJson,
                a.AfterJson,
                a.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }
}
