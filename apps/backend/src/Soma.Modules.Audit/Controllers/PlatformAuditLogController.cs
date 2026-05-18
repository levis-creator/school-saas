using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Dtos;
using Soma.Common.Permissions;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Services;

namespace Soma.Modules.Audit.Controllers;

[ApiController]
[Route("platform/audit-log")]
public sealed class PlatformAuditLogController : ControllerBase
{
    private readonly IPlatformAuditService _service;

    public PlatformAuditLogController(IPlatformAuditService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.AuditRead)]
    public Task<PaginatedResponse<PlatformAuditLogListItemDto>> List(
        [FromQuery] PlatformAuditLogFilterDto filter,
        [FromQuery] PaginationDto pagination,
        CancellationToken ct) =>
        _service.ListAsync(filter, pagination, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.AuditRead)]
    public async Task<ActionResult<PlatformAuditLogDetailDto>> Get(Guid id, CancellationToken ct)
    {
        var item = await _service.GetAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    // Streaming CSV export — accepts the same filter shape as List, capped at
    // MaxExportRows so a buggy filter can't drag the entire audit table.
    [HttpGet("export")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.AuditExport)]
    public async Task Export(
        [FromQuery] PlatformAuditLogFilterDto filter,
        CancellationToken ct)
    {
        const int MaxExportRows = 50_000;
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers["Content-Disposition"] =
            $"attachment; filename=\"audit-log-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv\"";

        await using var writer = new StreamWriter(Response.Body, Encoding.UTF8);
        await writer.WriteLineAsync(
            "created_at,school_id,school_subdomain,user_id,actor_email,actor_role,action,entity_type,entity_id,code,correlation_id");

        await foreach (var row in _service.StreamAsync(filter, MaxExportRows, ct))
        {
            await writer.WriteLineAsync(string.Join(',', [
                row.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                Csv(row.SchoolId.ToString()),
                Csv(row.SchoolSubdomain),
                Csv(row.UserId?.ToString()),
                Csv(row.UserEmail),
                Csv(row.ActorRole),
                Csv(row.Action.ToString()),
                Csv(row.EntityType),
                Csv(row.EntityId),
                Csv(row.Code),
                Csv(row.CorrelationId)
            ]));
        }
        await writer.FlushAsync(ct);
    }

    // RFC 4180-style CSV cell: wrap in double quotes if it contains a comma,
    // quote, or newline; escape inner quotes by doubling them.
    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }
        if (value.IndexOfAny([',', '"', '\n', '\r']) < 0)
        {
            return value;
        }
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
