namespace Soma.Modules.Audit.Entities;

// Intentionally NOT ITenantScoped: most rows carry a SchoolId (set by the
// tenant-scoped IAuditService + AuditLogInterceptor), but platform-only events
// — platform-admin login, future platform-side actions — write with SchoolId
// = null. Keeping ITenantScoped here would forbid those rows via the
// auto-generated query filter. Tenant readers (IAuditService.ListAsync /
// GetAsync) apply the school filter explicitly instead.
public class AuditLog
{
    public Guid Id { get; set; }
    public Guid? SchoolId { get; set; }
    public Guid? UserId { get; set; }

    // Denormalised actor identity snapshotted at write-time so the trail
    // survives later soft- or hard-delete of the user. Live joins on UserId
    // are kept as a fallback for legacy rows that pre-date this columns
    // (rows written before the 20260513-AddActorSnapshotToAuditLog migration).
    public string? ActorEmail { get; set; }
    public string? ActorRole { get; set; }

    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = null!;
    public string EntityId { get; set; } = null!;

    // JSONB snapshots; null when the action is Created (Before) or Deleted (After).
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }

    public string? CorrelationId { get; set; }

    // Free-text label used for business events (e.g. "logo.uploaded",
    // "subscription.upgraded"). Empty for entity-level audits.
    public string? Code { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
