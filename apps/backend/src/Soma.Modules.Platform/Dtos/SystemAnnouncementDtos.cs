using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Dtos;

// Full admin view — every field. Used by /platform/announcements.
public sealed record AnnouncementDto(
    Guid Id,
    AnnouncementSeverity Severity,
    AnnouncementAudience Audience,
    string Message,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static AnnouncementDto From(SystemAnnouncement a) => new(
        a.Id, a.Severity, a.Audience, a.Message, a.StartsAt, a.EndsAt, a.IsActive,
        a.CreatedAt, a.UpdatedAt);
}

public sealed record CreateAnnouncementDto(
    AnnouncementSeverity Severity,
    AnnouncementAudience Audience,
    string Message,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    bool IsActive);

public sealed record UpdateAnnouncementDto(
    AnnouncementSeverity Severity,
    AnnouncementAudience Audience,
    string Message,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    bool IsActive);

// Public-facing projection — strips audit fields + IsActive (consumers see
// only what's currently displayable). Audience is omitted because the server
// filters by it before responding; clients should never need to interpret it.
public sealed record PublicAnnouncementDto(
    Guid Id,
    AnnouncementSeverity Severity,
    string Message,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt)
{
    public static PublicAnnouncementDto From(SystemAnnouncement a) => new(
        a.Id, a.Severity, a.Message, a.StartsAt, a.EndsAt);
}
