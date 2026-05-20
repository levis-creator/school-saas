using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/schools/{schoolId:guid}/feature-overrides")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.Platform)]
public sealed class PlatformSchoolFeatureOverridesController : ControllerBase
{
    private readonly IPlatformSchoolFeatureOverridesService _service;

    public PlatformSchoolFeatureOverridesController(IPlatformSchoolFeatureOverridesService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.FeaturesRead)]
    public Task<IReadOnlyList<SchoolFeatureOverrideDto>> List(Guid schoolId, CancellationToken ct) =>
        _service.ListAsync(schoolId, ct);

    [HttpPut("{featureCode}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.FeaturesWrite)]
    public async Task<ActionResult<SchoolFeatureOverrideDto>> Upsert(
        Guid schoolId,
        string featureCode,
        [FromBody] UpsertSchoolFeatureOverrideDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }
        var updated = await _service.UpsertAsync(schoolId, featureCode, request, actingUserId, ct);
        return Ok(updated);
    }

    private bool TryGetActingUserId(out Guid id)
    {
        var raw = User.FindFirstValue(SomaJwtClaims.Sub);
        return Guid.TryParse(raw, out id);
    }
}
