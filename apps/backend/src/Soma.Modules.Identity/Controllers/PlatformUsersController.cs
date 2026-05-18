using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.PlatformRoles;
using Soma.Modules.Identity.Dtos.PlatformUsers;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("platform/users")]
public sealed class PlatformUsersController : ControllerBase
{
    private readonly IPlatformUsersService _service;
    private readonly IPlatformRolesService _rolesService;

    public PlatformUsersController(
        IPlatformUsersService service,
        IPlatformRolesService rolesService)
    {
        _service = service;
        _rolesService = rolesService;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.UsersRead)]
    public Task<PaginatedResponse<PlatformUserListItemDto>> List(
        [FromQuery] PaginationDto pagination,
        [FromQuery] string? search,
        CancellationToken ct) =>
        _service.ListAsync(pagination, search, ct);

    [HttpPost]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.UsersWrite)]
    public async Task<ActionResult<PlatformUserResponseDto>> Create(
        [FromBody] CreatePlatformUserDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }

        var created = await _service.CreateAsync(request, actingUserId, ct);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.UsersWrite)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }

        await _service.DeactivateAsync(id, actingUserId, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/permissions")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.UsersRead)]
    public Task<PlatformUserPermissionsDto> GetPermissions(Guid id, CancellationToken ct) =>
        _rolesService.GetUserPermissionsAsync(id, ct);

    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.PermissionsAssign)]
    public async Task<ActionResult<PlatformUserPermissionsDto>> UpdatePermissions(
        Guid id,
        [FromBody] UpdateUserPermissionOverridesDto request,
        CancellationToken ct)
    {
        if (!TryGetActingUserId(out var actingUserId))
        {
            return Unauthorized();
        }

        return Ok(await _rolesService.UpdateUserOverridesAsync(id, request, actingUserId, ct));
    }

    private bool TryGetActingUserId(out Guid id)
    {
        var raw = User.FindFirstValue(SomaJwtClaims.Sub);
        return Guid.TryParse(raw, out id);
    }
}
