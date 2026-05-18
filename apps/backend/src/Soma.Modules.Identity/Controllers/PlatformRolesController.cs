using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.PlatformRoles;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("platform/roles")]
public sealed class PlatformRolesController : ControllerBase
{
    private readonly IPlatformRolesService _service;

    public PlatformRolesController(IPlatformRolesService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.RolesRead)]
    public async Task<ActionResult<PlatformRolesListResponse>> List(CancellationToken ct)
    {
        var roles = await _service.ListAsync(ct);
        return Ok(new PlatformRolesListResponse(roles, PlatformPermissionRegistry.All));
    }

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.RolesWrite)]
    public async Task<ActionResult<PlatformRoleDto>> Create(
        [FromBody] CreatePlatformRoleDto request,
        CancellationToken ct)
    {
        var role = await _service.CreateRoleAsync(request, ct);
        return CreatedAtAction(nameof(List), new { id = role.Id }, role);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.RolesWrite)]
    public async Task<ActionResult<PlatformRoleDto>> Update(
        Guid id,
        [FromBody] UpdatePlatformRoleDto request,
        CancellationToken ct) =>
        Ok(await _service.UpdateRoleAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.RolesWrite)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteRoleAsync(id, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.RolesWrite)]
    public async Task<ActionResult<PlatformRoleDto>> UpdatePermissions(
        Guid id,
        [FromBody] UpdateRolePermissionsDto request,
        CancellationToken ct) =>
        Ok(await _service.UpdateRolePermissionsAsync(id, request, ct));
}
