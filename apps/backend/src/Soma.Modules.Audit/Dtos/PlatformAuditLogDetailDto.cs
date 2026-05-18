using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Dtos;

public sealed record PlatformAuditLogDetailDto(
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
    string? BeforeJson,
    string? AfterJson,
    DateTimeOffset CreatedAt);
