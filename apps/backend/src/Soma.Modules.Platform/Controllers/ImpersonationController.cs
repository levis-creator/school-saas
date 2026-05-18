using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/impersonate")]
public sealed class ImpersonationController : ControllerBase
{
    private readonly IImpersonationService _service;

    public ImpersonationController(IImpersonationService service)
    {
        _service = service;
    }

    [HttpPost("start")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.Impersonate)]
    public async Task<ActionResult<ImpersonationTokenDto>> Start(
        [FromBody] StartImpersonationDto request,
        CancellationToken ct)
    {
        var platformUserRaw = User.FindFirstValue(SomaJwtClaims.Sub);
        if (!Guid.TryParse(platformUserRaw, out var platformUserId))
        {
            return Unauthorized();
        }

        var token = await _service.StartAsync(request, platformUserId, ct);
        return Ok(token);
    }
}
