using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;

namespace Soma.Infrastructure.Audit;

public sealed class AuditService : IAuditService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _http;

    public AuditService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        ICurrentUser user,
        IClock clock,
        IHttpContextAccessor http)
    {
        _db = db;
        _currentSchool = currentSchool;
        _user = user;
        _clock = clock;
        _http = http;
    }

    public async Task LogAsync(
        string entityType,
        string entityId,
        AuditAction action,
        string? code,
        string? beforeJson = null,
        string? afterJson = null,
        Guid? actorIdOverride = null,
        string? actorEmailOverride = null,
        CancellationToken ct = default)
    {
        if (!_currentSchool.IsResolved)
        {
            return;
        }

        // Authenticated ICurrentUser wins when the call site doesn't pass an
        // explicit override. Login flows use the overrides because the
        // password check happens before the JWT exists in the request scope.
        var actorId = actorIdOverride ?? (_user.IsAuthenticated ? _user.Id : (Guid?)null);
        var actorEmail = actorEmailOverride ?? (_user.IsAuthenticated ? _user.Email : null);
        var actorRole = _user.IsAuthenticated ? _user.RoleSlug : null;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _currentSchool.Id,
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

    public async Task<PaginatedResponse<AuditLogListItemDto>> ListAsync(PaginationDto pagination, CancellationToken ct = default)
    {
        if (!_currentSchool.IsResolved)
        {
            // No tenant scope = nothing to return. Refuse silently rather than
            // 500 — controllers gate on auth, so the only way here is a misuse.
            return new PaginatedResponse<AuditLogListItemDto>([], 1, pagination.PageSize, 0);
        }

        var page = Math.Max(1, pagination.Page);
        var size = Math.Clamp(pagination.PageSize, 1, 200);

        // AuditLog is no longer ITenantScoped (so platform-only events can write
        // with null SchoolId). Tenant readers MUST filter explicitly — without
        // this guard a school could see another tenant's rows.
        var schoolId = _currentSchool.Id;
        var query = _db.AuditLogs
            .Where(a => a.SchoolId == schoolId)
            .OrderByDescending(a => a.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .Select(a => AuditLogListItemDto.From(a))
            .ToListAsync(ct);

        return new PaginatedResponse<AuditLogListItemDto>(items, page, size, total);
    }

    public async Task<AuditLogDetailDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        if (!_currentSchool.IsResolved)
        {
            return null;
        }
        // Same tenant-isolation rationale as ListAsync.
        var schoolId = _currentSchool.Id;
        var row = await _db.AuditLogs
            .FirstOrDefaultAsync(a => a.Id == id && a.SchoolId == schoolId, ct);
        return row is null ? null : AuditLogDetailDto.From(row);
    }
}
