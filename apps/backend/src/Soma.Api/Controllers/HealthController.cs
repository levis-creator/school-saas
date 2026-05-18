using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Abstractions;

namespace Soma.Api.Controllers;

[ApiController]
[Route("health")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    private readonly IClock _clock;

    public HealthController(IClock clock)
    {
        _clock = clock;
    }

    [HttpGet("live")]
    public IActionResult Live() => Ok(new
    {
        status = "ok",
        timestamp = _clock.UtcNow,
    });
}
