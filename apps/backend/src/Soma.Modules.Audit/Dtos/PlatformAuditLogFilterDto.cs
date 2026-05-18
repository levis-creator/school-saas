using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Dtos;

// Filters bound from query string. All optional — empty filter means
// "everything across all tenants, paginated chronologically (newest first)".
public sealed record PlatformAuditLogFilterDto
{
    public Guid? SchoolId { get; init; }
    public Guid? UserId { get; init; }
    public AuditAction? Action { get; init; }
    public string? EntityType { get; init; }
    public string? Code { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
