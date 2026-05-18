using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("public/schools")]
[AllowAnonymous]
public sealed class OnboardingController : ControllerBase
{
    private readonly IOnboardingService _service;

    public OnboardingController(IOnboardingService service)
    {
        _service = service;
    }

    [HttpGet("availability")]
    public async Task<ActionResult<SubdomainAvailabilityDto>> CheckSubdomain(
        [FromQuery] string subdomain,
        CancellationToken ct) =>
        Ok(await _service.CheckSubdomainAsync(subdomain, ct));

    [HttpPost("register")]
    public async Task<ActionResult<RegisterSchoolResponseDto>> Register(
        [FromBody] RegisterSchoolDto request,
        CancellationToken ct) =>
        Ok(await _service.RegisterAsync(request, ct));

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(
        [FromBody] VerifySchoolDto request,
        CancellationToken ct)
    {
        await _service.VerifyAsync(request, ct);
        return NoContent();
    }
}
