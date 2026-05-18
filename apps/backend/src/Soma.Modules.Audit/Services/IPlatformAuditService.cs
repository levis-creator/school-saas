using Soma.Common.Dtos;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Services;

// Cross-tenant audit reader + writer used by the platform-admin console.
// Separate from IAuditService (which is tenant-scoped and silently drops
// writes when no school is in scope) because platform operators act across
// every tenant, and some events (tier catalog, renewal job) have no
// owning school at all.
public interface IPlatformAuditService
{
    Task<PaginatedResponse<PlatformAuditLogListItemDto>> ListAsync(
        PlatformAuditLogFilterDto filter,
        PaginationDto pagination,
        CancellationToken ct = default);

    Task<PlatformAuditLogDetailDto?> GetAsync(Guid id, CancellationToken ct = default);

    // Streams rows matching the filter. Caller is responsible for the limit
    // (passed in to keep the controller's "max-rows" policy out of the service).
    IAsyncEnumerable<PlatformAuditLogListItemDto> StreamAsync(
        PlatformAuditLogFilterDto filter,
        int maxRows,
        CancellationToken ct = default);

    // Write a platform-side audit row. `schoolId` is nullable: pass the id of
    // the affected school when the event is school-scoped (suspend, change
    // tier, mark invoice paid); pass null for catalog-level events (tier
    // CRUD, renewal job run). Actor is resolved from ICurrentUser via the
    // platform_users table — operators are not in the Users table.
    Task LogAsync(
        string entityType,
        string entityId,
        AuditAction action,
        string? code,
        Guid? schoolId = null,
        string? beforeJson = null,
        string? afterJson = null,
        CancellationToken ct = default);
}
