using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Dtos;

public sealed record AuditLogListItemDto(
    Guid Id,
    Guid? UserId,
    string? ActorEmail,
    string? ActorRole,
    AuditAction Action,
    string EntityType,
    string EntityId,
    string? Code,
    string? CorrelationId,
    DateTimeOffset CreatedAt)
{
    public static AuditLogListItemDto From(AuditLog log) => new(
        log.Id,
        log.UserId,
        log.ActorEmail,
        log.ActorRole,
        log.Action,
        log.EntityType,
        log.EntityId,
        log.Code,
        log.CorrelationId,
        log.CreatedAt);
}
