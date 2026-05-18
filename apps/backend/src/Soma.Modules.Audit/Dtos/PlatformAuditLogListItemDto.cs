using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Dtos;

// Cross-tenant audit list row, enriched with the human-readable school
// subdomain and acting user's email so platform support tooling doesn't
// require chasing opaque UUIDs through the DB.
// SchoolId / SchoolSubdomain are nullable: platform-only events
// (platform-admin login etc.) write with school_id = null. UIs should render
// those rows as "Platform" / "—" rather than dropping them.
public sealed record PlatformAuditLogListItemDto(
    Guid Id,
    Guid? SchoolId,
    string? SchoolSubdomain,
    Guid? UserId,
    string? UserEmail,
    string? ActorRole,
    AuditAction Action,
    string EntityType,
    string EntityId,
    string? Code,
    string? CorrelationId,
    DateTimeOffset CreatedAt);
