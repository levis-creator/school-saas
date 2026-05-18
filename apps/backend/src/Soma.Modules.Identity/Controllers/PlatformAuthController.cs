using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("platform/auth")]
[AllowAnonymous]
public sealed class PlatformAuthController : ControllerBase
{
    private readonly IPlatformIdentityService _service;

    public PlatformAuthController(IPlatformIdentityService service)
    {
        _service = service;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken ct)
    {
        var response = await _service.LoginAsync(request, ct);
        return Ok(response);
    }
}
