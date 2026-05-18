using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

// Platform-scheme only — no school subdomain context. Per-action policies
// gate by platform permission (scheme is enforced by the policy itself).
[ApiController]
[Route("platform/schools")]
public sealed class PlatformSchoolsController : ControllerBase
{
    private readonly IPlatformSchoolsService _service;

    public PlatformSchoolsController(IPlatformSchoolsService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsRead)]
    public Task<IReadOnlyList<PlatformSchoolDto>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        CancellationToken ct = default) =>
        _service.ListAsync(page, pageSize, search, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsRead)]
    public async Task<ActionResult<PlatformSchoolDto>> Get(Guid id, CancellationToken ct)
    {
        var school = await _service.GetAsync(id, ct);
        return school is null ? NotFound() : Ok(school);
    }

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsWrite)]
    public async Task<ActionResult<CreatePlatformSchoolResponseDto>> Create(
        [FromBody] CreatePlatformSchoolDto request,
        CancellationToken ct)
    {
        var response = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = response.SchoolId }, response);
    }

    [HttpPost("check-subdomain")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsWrite)]
    public Task<SubdomainAvailabilityDto> CheckSubdomain(
        [FromBody] CheckSubdomainDto request,
        CancellationToken ct) =>
        _service.CheckSubdomainAsync(request.Subdomain, ct);

    [HttpPost("{id:guid}/resend-invite")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsWrite)]
    public Task<ResendInviteResponseDto> ResendInvite(Guid id, CancellationToken ct) =>
        _service.ResendInviteAsync(id, ct);

    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsWrite)]
    public async Task<IActionResult> Suspend(Guid id, [FromBody] SuspendSchoolDto request, CancellationToken ct)
    {
        await _service.SuspendAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reactivate")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SchoolsWrite)]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _service.ReactivateAsync(id, ct);
        return NoContent();
    }
}
