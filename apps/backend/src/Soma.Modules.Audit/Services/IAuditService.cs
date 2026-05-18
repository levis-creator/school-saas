using Soma.Common.Dtos;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Services;

public interface IAuditService
{
    // Logs a business-meaningful event (e.g. logo upload, role change). Entity-
    // level mutations are captured automatically by AuditLogInterceptor.
    //
    // actorIdOverride / actorEmailOverride: used by callers that know the actor's
    // identity but where the request is still unauthenticated at the time of the
    // call. Login is the canonical example — the password check has succeeded but
    // the JWT hasn't been issued yet, so ICurrentUser.IsAuthenticated == false.
    // For failed logins, set actorEmailOverride to the attempted email and leave
    // actorIdOverride null; do NOT distinguish "user not found" from "bad
    // password" in the audit code, otherwise the log leaks account existence.
    Task LogAsync(
        string entityType,
        string entityId,
        AuditAction action,
        string? code,
        string? beforeJson = null,
        string? afterJson = null,
        Guid? actorIdOverride = null,
        string? actorEmailOverride = null,
        CancellationToken ct = default);

    Task<PaginatedResponse<AuditLogListItemDto>> ListAsync(PaginationDto pagination, CancellationToken ct = default);

    Task<AuditLogDetailDto?> GetAsync(Guid id, CancellationToken ct = default);
}
