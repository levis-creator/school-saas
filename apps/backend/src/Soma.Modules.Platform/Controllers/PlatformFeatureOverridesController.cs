using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/feature-overrides")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformFeatureOverridesController : ControllerBase
{
    private readonly IPlatformFeatureOverridesService _service;

    public PlatformFeatureOverridesController(IPlatformFeatureOverridesService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.FeaturesRead)]
    public Task<IReadOnlyList<FeatureOverrideDto>> List(CancellationToken ct) =>
        _service.ListAsync(ct);

    [HttpPut("{featureCode}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.FeaturesWrite)]
    public async Task<ActionResult<FeatureOverrideDto>> Update(
        string featureCode,
        [FromBody] UpdateFeatureOverrideDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }
        var updated = await _service.UpdateAsync(featureCode, request, actingUserId, ct);
        return Ok(updated);
    }

    private bool TryGetActingUserId(out Guid id)
    {
        var raw = User.FindFirstValue(SomaJwtClaims.Sub);
        return Guid.TryParse(raw, out id);
    }
}
