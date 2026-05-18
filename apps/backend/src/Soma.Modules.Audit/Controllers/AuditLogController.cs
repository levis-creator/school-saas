using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
using Soma.Common.Features;
using Soma.Modules.Audit.Dtos;
using Soma.Modules.Audit.Permissions;
using Soma.Modules.Audit.Services;

namespace Soma.Modules.Audit.Controllers;

[ApiController]
[Route("audit-log")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.AuditLog)]
public sealed class AuditLogController : ControllerBase
{
    private readonly IAuditService _service;

    public AuditLogController(IAuditService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "Permission:" + AuditPermissions.Read)]
    public Task<PaginatedResponse<AuditLogListItemDto>> List([FromQuery] PaginationDto pagination, CancellationToken ct) =>
        _service.ListAsync(pagination, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Permission:" + AuditPermissions.Read)]
    public async Task<ActionResult<AuditLogDetailDto>> Get(Guid id, CancellationToken ct)
    {
        var item = await _service.GetAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }
}
