using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.Users;
using Soma.Modules.Identity.Permissions;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("users")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _service;

    public UsersController(IUserService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Read)]
    public Task<PaginatedResponse<UserListItemDto>> List(
        [FromQuery] PaginationDto pagination,
        [FromQuery] string? search,
        CancellationToken ct) =>
        _service.ListAsync(pagination, search, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Read)]
    public async Task<ActionResult<UserResponseDto>> Get(Guid id, CancellationToken ct)
    {
        var user = await _service.GetAsync(id, ct);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("invite")]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Invite)]
    public async Task<ActionResult<InviteUserResponseDto>> Invite([FromBody] InviteUserDto request, CancellationToken ct) =>
        Ok(await _service.InviteAsync(request, ct));

    [HttpPatch("{id:guid}")]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Write)]
    public async Task<ActionResult<UserResponseDto>> Update(Guid id, [FromBody] UpdateUserDto request, CancellationToken ct) =>
        Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/role")]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Write)]
    public async Task<ActionResult<UserResponseDto>> AssignRole(Guid id, [FromBody] AssignRoleDto request, CancellationToken ct) =>
        Ok(await _service.AssignRoleAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Permission:" + IdentityPermissions.Delete)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _service.DeactivateAsync(id, ct);
        return NoContent();
    }
}
