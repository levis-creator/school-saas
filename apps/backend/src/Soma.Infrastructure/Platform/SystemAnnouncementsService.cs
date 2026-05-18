using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Operates against PlatformDbContext so the table is not subject to RLS —
// announcements are platform-owned, not tenant-scoped.
//
// Audit baseline is handled by AuditInterceptor (registered globally per §15
// of prompt.md); per-call IAuditService is only needed for business events
// that aren't a plain Create/Update/Delete, of which there are none here.
public sealed class SystemAnnouncementsService : ISystemAnnouncementsService
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;

    public SystemAnnouncementsService(PlatformDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<AnnouncementDto>> ListAsync(
        AnnouncementAudience? audience,
        AnnouncementSeverity? severity,
        CancellationToken ct = default)
    {
        var query = _db.SystemAnnouncements.AsQueryable();
        if (audience is not null)
        {
            query = query.Where(a => a.Audience == audience.Value);
        }
        if (severity is not null)
        {
            query = query.Where(a => a.Severity == severity.Value);
        }

        var rows = await query
            .OrderByDescending(a => a.StartsAt)
            .ToListAsync(ct);

        return rows.Select(AnnouncementDto.From).ToList();
    }

    public async Task<AnnouncementDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await _db.SystemAnnouncements.FirstOrDefaultAsync(a => a.Id == id, ct);
        return row is null ? null : AnnouncementDto.From(row);
    }

    public async Task<AnnouncementDto> CreateAsync(
        CreateAnnouncementDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        Validate(request.Message, request.StartsAt, request.EndsAt);

        var now = _clock.UtcNow;
        var entity = new SystemAnnouncement
        {
            Id = Guid.CreateVersion7(),
            Severity = request.Severity,
            Audience = request.Audience,
            Message = request.Message.Trim(),
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            IsActive = request.IsActive,
            CreatedAt = now,
            CreatedBy = actingUserId,
        };

        _db.SystemAnnouncements.Add(entity);
        await _db.SaveChangesAsync(ct);
        return AnnouncementDto.From(entity);
    }

    public async Task<AnnouncementDto> UpdateAsync(
        Guid id,
        UpdateAnnouncementDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        Validate(request.Message, request.StartsAt, request.EndsAt);

        var entity = await _db.SystemAnnouncements.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("announcement_not_found", "Announcement not found.");

        entity.Severity = request.Severity;
        entity.Audience = request.Audience;
        entity.Message = request.Message.Trim();
        entity.StartsAt = request.StartsAt;
        entity.EndsAt = request.EndsAt;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;
        entity.UpdatedBy = actingUserId;

        await _db.SaveChangesAsync(ct);
        return AnnouncementDto.From(entity);
    }

    public async Task DeleteAsync(Guid id, Guid actingUserId, CancellationToken ct = default)
    {
        var entity = await _db.SystemAnnouncements.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("announcement_not_found", "Announcement not found.");

        // Hard delete is fine here — announcements aren't a tenant-scoped
        // entity with downstream FKs, and audit history is captured by the
        // global AuditInterceptor regardless.
        _ = actingUserId; // logged via AuditInterceptor's actor resolution
        _db.SystemAnnouncements.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PublicAnnouncementDto>> GetActiveForAsync(
        AnnouncementAudience audience,
        CancellationToken ct = default)
    {
        // Defence in depth: Admins announcements are never exposed via the
        // public endpoint, even if a caller passes audience=Admins.
        if (audience == AnnouncementAudience.Admins)
        {
            return Array.Empty<PublicAnnouncementDto>();
        }

        var now = _clock.UtcNow;

        var rows = await _db.SystemAnnouncements
            .Where(a => a.IsActive)
            .Where(a => a.Audience == AnnouncementAudience.All || a.Audience == audience)
            .Where(a => a.StartsAt <= now)
            .Where(a => a.EndsAt == null || a.EndsAt > now)
            .OrderByDescending(a => a.Severity) // Error > Warning > Info (string ordering matches)
            .ThenByDescending(a => a.StartsAt)
            .ToListAsync(ct);

        return rows.Select(PublicAnnouncementDto.From).ToList();
    }

    private static void Validate(string message, DateTimeOffset startsAt, DateTimeOffset? endsAt)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new DomainException("missing_message", "Announcement message cannot be empty.");
        }
        if (message.Length > 500)
        {
            throw new DomainException("message_too_long", "Announcement message exceeds 500 characters.");
        }
        if (endsAt is not null && endsAt.Value <= startsAt)
        {
            throw new DomainException("invalid_schedule", "Announcement end time must be after its start time.");
        }
    }
}
