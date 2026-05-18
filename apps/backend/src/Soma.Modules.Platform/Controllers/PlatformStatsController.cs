using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/stats")]
public sealed class PlatformStatsController : ControllerBase
{
    private readonly IPlatformSchoolsService _service;

    public PlatformStatsController(IPlatformSchoolsService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.StatsRead)]
    public Task<PlatformStatsDto> Get(CancellationToken ct) => _service.GetStatsAsync(ct);
}
