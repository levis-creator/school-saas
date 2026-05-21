using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Permissions;
using Soma.Modules.Students.Services;

namespace Soma.Modules.Students.Controllers;

[ApiController]
[Route("students/{studentId:guid}/guardians")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Students)]
public sealed class GuardiansController : ControllerBase
{
    private readonly IGuardianService _service;

    public GuardiansController(IGuardianService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = StudentsPolicies.ReadAny)]
    public Task<IReadOnlyList<GuardianResponseDto>> List(Guid studentId, CancellationToken ct) =>
        _service.ListForStudentAsync(studentId, ct);

    [HttpPost]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<GuardianResponseDto>> Create(
        Guid studentId,
        [FromBody] CreateGuardianDto request,
        CancellationToken ct) =>
        Ok(await _service.CreateForStudentAsync(studentId, request, ct));

    [HttpPatch("{guardianId:guid}")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<GuardianResponseDto>> Update(
        Guid studentId,
        Guid guardianId,
        [FromBody] UpdateGuardianDto request,
        CancellationToken ct) =>
        Ok(await _service.UpdateAsync(studentId, guardianId, request, ct));

    [HttpPost("link")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<GuardianResponseDto>> Link(
        Guid studentId,
        [FromBody] LinkGuardianDto request,
        CancellationToken ct) =>
        Ok(await _service.LinkExistingAsync(studentId, request, ct));

    [HttpDelete("{guardianId:guid}")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<IActionResult> Unlink(Guid studentId, Guid guardianId, CancellationToken ct)
    {
        await _service.UnlinkAsync(studentId, guardianId, ct);
        return NoContent();
    }

    // Link/unlink the guardian's user account (drives the parent children scope).
    [HttpPut("{guardianId:guid}/user")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<GuardianResponseDto>> SetUser(
        Guid studentId,
        Guid guardianId,
        [FromBody] LinkUserDto request,
        CancellationToken ct) =>
        Ok(await _service.SetUserAsync(studentId, guardianId, request.UserId, ct));

    // Absolute route — guardian search isn't scoped to a single student (it
    // powers the "link an existing guardian" picker across the tenant). Gated on
    // Write, not Read: it's only used in the link flow, and a tenant-wide
    // guardian list shouldn't be exposed to scoped (parent/student) readers.
    [HttpGet("~/guardians")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public Task<IReadOnlyList<GuardianSearchItemDto>> Search([FromQuery] string? search, CancellationToken ct) =>
        _service.SearchAsync(search, ct);
}
