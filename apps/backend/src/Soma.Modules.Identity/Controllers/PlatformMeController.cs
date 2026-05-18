using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("platform/me")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformMeController : ControllerBase
{
    private readonly IPlatformMeService _service;

    public PlatformMeController(IPlatformMeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var permissions = User.FindAll(SomaJwtClaims.Permission)
            .Select(c => c.Value)
            .ToArray();

        var sub = User.FindFirstValue(SomaJwtClaims.Sub);
        if (!Guid.TryParse(sub, out var userId))
        {
            return Unauthorized();
        }

        var profile = await _service.GetProfileAsync(userId, ct);
        if (profile is null)
        {
            return Unauthorized();
        }

        return Ok(new
        {
            sub,
            roleId = User.FindFirstValue(SomaJwtClaims.RoleId),
            roleSlug = User.FindFirstValue(SomaJwtClaims.RoleSlug),
            platformUser = User.FindFirstValue(SomaJwtClaims.PlatformUser),
            email = profile.Email,
            firstName = profile.FirstName,
            lastName = profile.LastName,
            permissions,
        });
    }
}
