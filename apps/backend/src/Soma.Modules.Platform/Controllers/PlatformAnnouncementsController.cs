using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/announcements")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformAnnouncementsController : ControllerBase
{
    private readonly ISystemAnnouncementsService _service;

    public PlatformAnnouncementsController(ISystemAnnouncementsService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.ContentRead)]
    public Task<IReadOnlyList<AnnouncementDto>> List(
        [FromQuery] AnnouncementAudience? audience,
        [FromQuery] AnnouncementSeverity? severity,
        CancellationToken ct) =>
        _service.ListAsync(audience, severity, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.ContentRead)]
    public async Task<ActionResult<AnnouncementDto>> Get(Guid id, CancellationToken ct)
    {
        var dto = await _service.GetAsync(id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.ContentWrite)]
    public async Task<ActionResult<AnnouncementDto>> Create(
        [FromBody] CreateAnnouncementDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }
        var created = await _service.CreateAsync(request, actingUserId, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.ContentWrite)]
    public async Task<ActionResult<AnnouncementDto>> Update(
        Guid id,
        [FromBody] UpdateAnnouncementDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }
        var updated = await _service.UpdateAsync(id, request, actingUserId, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.ContentWrite)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }
        await _service.DeleteAsync(id, actingUserId, ct);
        return NoContent();
    }

    private bool TryGetActingUserId(out Guid id)
    {
        var raw = User.FindFirstValue(SomaJwtClaims.Sub);
        return Guid.TryParse(raw, out id);
    }
}
