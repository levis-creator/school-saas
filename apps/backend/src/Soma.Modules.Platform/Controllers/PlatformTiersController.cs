using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

// CRUD over the subscription-tier catalog. Mirrors the per-action policy layout
// used elsewhere in /platform/* so each verb gates on the narrowest permission.
[ApiController]
[Route("platform/tiers")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformTiersController : ControllerBase
{
    private readonly IPlatformTiersService _service;

    public PlatformTiersController(IPlatformTiersService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersRead)]
    public Task<IReadOnlyList<PlatformTierDto>> List(
        [FromQuery] bool includeInactive = true,
        CancellationToken ct = default) =>
        _service.ListAsync(includeInactive, ct);

    // Static catalog (every code in SomaFeatureRegistry). The tier-editor form
    // renders one switch per entry; tier.features stays a free-form string list
    // so legacy/non-catalog values still round-trip cleanly.
    [HttpGet("feature-catalog")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersRead)]
    public IReadOnlyList<FeatureCatalogEntryDto> FeatureCatalog() =>
        _service.ListFeatureCatalog();

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersRead)]
    public async Task<ActionResult<PlatformTierDto>> Get(Guid id, CancellationToken ct)
    {
        var dto = await _service.GetAsync(id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersWrite)]
    public async Task<ActionResult<PlatformTierDto>> Create(
        [FromBody] CreateTierDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersWrite)]
    public Task<PlatformTierDto> Update(
        Guid id,
        [FromBody] UpdateTierDto request,
        CancellationToken ct) =>
        _service.UpdateAsync(id, request, ct);

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersWrite)]
    public Task<PlatformTierDto> Activate(Guid id, CancellationToken ct) =>
        _service.ActivateAsync(id, ct);

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersWrite)]
    public Task<PlatformTierDto> Deactivate(Guid id, CancellationToken ct) =>
        _service.DeactivateAsync(id, ct);
}
