using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Dtos;

public sealed record AuditLogDetailDto(
    Guid Id,
    Guid? UserId,
    string? ActorEmail,
    string? ActorRole,
    AuditAction Action,
    string EntityType,
    string EntityId,
    string? Code,
    string? CorrelationId,
    string? BeforeJson,
    string? AfterJson,
    DateTimeOffset CreatedAt)
{
    public static AuditLogDetailDto From(AuditLog log) => new(
        log.Id,
        log.UserId,
        log.ActorEmail,
        log.ActorRole,
        log.Action,
        log.EntityType,
        log.EntityId,
        log.Code,
        log.CorrelationId,
        log.BeforeJson,
        log.AfterJson,
        log.CreatedAt);
}
