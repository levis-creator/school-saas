using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

// Platform-scheme — operators manage SchoolSubscription rows across every
// tenant (assign tier, change tier, suspend/cancel/reactivate, create on
// onboarding). Mirrors the per-action policy layout used by
// PlatformSchoolsController.
[ApiController]
[Route("platform/subscriptions")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformSubscriptionsController : ControllerBase
{
    private readonly IPlatformSubscriptionsService _service;

    public PlatformSubscriptionsController(IPlatformSubscriptionsService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsRead)]
    public Task<IReadOnlyList<PlatformSubscriptionDto>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] Guid? schoolId = null,
        [FromQuery] SubscriptionStatus? status = null,
        CancellationToken ct = default) =>
        _service.ListAsync(page, pageSize, schoolId, status, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsRead)]
    public async Task<ActionResult<PlatformSubscriptionDto>> Get(Guid id, CancellationToken ct)
    {
        var sub = await _service.GetAsync(id, ct);
        return sub is null ? NotFound() : Ok(sub);
    }

    // Bundled school view used by the school-detail Subscription tab.
    // Lives under /platform/schools/{id}/subscription rather than the
    // /platform/subscriptions/ prefix to match where operators naturally
    // navigate ("show me everything about this school").
    [HttpGet("/platform/schools/{schoolId:guid}/subscription")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsRead)]
    public async Task<ActionResult<PlatformSchoolSubscriptionDto>> GetForSchool(
        Guid schoolId,
        CancellationToken ct)
    {
        var bundle = await _service.GetForSchoolAsync(schoolId, ct);
        return bundle is null ? NotFound() : Ok(bundle);
    }

    // Companion lookup used by the create-subscription form. Gated by
    // platform.tiers.read (NOT subscriptions.read) — the tier catalog is now
    // owned by the tier-management module, and "can read tiers" is the
    // narrowest permission that lets you populate the picker.
    [HttpGet("/platform/subscription-tiers")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.TiersRead)]
    public Task<IReadOnlyList<SubscriptionTierDto>> ListTiers(CancellationToken ct) =>
        _service.ListTiersAsync(ct);

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsWrite)]
    public async Task<ActionResult<PlatformSubscriptionDto>> Create(
        [FromBody] CreateSubscriptionDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/change-tier")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsWrite)]
    public async Task<ActionResult<PlatformSubscriptionDto>> ChangeTier(
        Guid id,
        [FromBody] ChangeSubscriptionTierDto request,
        CancellationToken ct) =>
        Ok(await _service.ChangeTierAsync(id, request, ct));

    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsWrite)]
    public async Task<IActionResult> Suspend(
        Guid id,
        [FromBody] SuspendSubscriptionDto request,
        CancellationToken ct)
    {
        await _service.SuspendAsync(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reactivate")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsWrite)]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _service.ReactivateAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.SubscriptionsWrite)]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] CancelSubscriptionDto request,
        CancellationToken ct)
    {
        await _service.CancelAsync(id, request, ct);
        return NoContent();
    }
}
