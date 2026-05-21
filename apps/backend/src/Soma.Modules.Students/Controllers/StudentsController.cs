using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Common.Features;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Permissions;
using Soma.Modules.Students.Services;

namespace Soma.Modules.Students.Controllers;

[ApiController]
[Route("students")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Students)]
public sealed class StudentsController : ControllerBase
{
    private readonly IStudentService _service;

    public StudentsController(IStudentService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = StudentsPolicies.ReadAny)]
    public Task<PaginatedResponse<StudentListItemDto>> List(
        [FromQuery] PaginationDto pagination,
        [FromQuery] string? search,
        [FromQuery] Guid? classId,
        CancellationToken ct) =>
        _service.ListAsync(pagination, search, classId, ct);

    // Read-only class list for filters/pickers. Route is unambiguous against
    // Get below because that one is constrained to a Guid.
    [HttpGet("classes")]
    [Authorize(Policy = StudentsPolicies.ReadAny)]
    public Task<IReadOnlyList<ClassListItemDto>> ListClasses(CancellationToken ct) =>
        _service.ListClassesAsync(ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = StudentsPolicies.ReadAny)]
    public async Task<ActionResult<StudentResponseDto>> Get(Guid id, CancellationToken ct)
    {
        var student = await _service.GetAsync(id, ct);
        return student is null ? NotFound() : Ok(student);
    }

    [HttpPost]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> Create(
        [FromBody] CreateStudentDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> Update(
        Guid id,
        [FromBody] UpdateStudentDto request,
        CancellationToken ct) =>
        Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/transfer")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> Transfer(
        Guid id,
        [FromBody] TransferStudentDto request,
        CancellationToken ct) =>
        Ok(await _service.TransferAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    // Photos are served through this authed endpoint (not a public URL) so they
    // respect the same tenant + permission checks as the rest of the module.
    private const long MaxPhotoBytes = 5 * 1024 * 1024;

    [HttpGet("{id:guid}/photo")]
    [Authorize(Policy = StudentsPolicies.ReadAny)]
    public async Task<IActionResult> GetPhoto(Guid id, CancellationToken ct)
    {
        var photo = await _service.GetPhotoAsync(id, ct);
        return photo is null ? NotFound() : File(photo.Content, photo.ContentType);
    }

    [HttpPost("{id:guid}/photo")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> SetPhoto(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new DomainException("empty_photo", "No photo file was uploaded.");
        }
        if (file.Length > MaxPhotoBytes)
        {
            throw new DomainException("photo_too_large", "Photo must be 5 MB or smaller.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await _service.SetPhotoAsync(id, stream, file.ContentType, ct));
    }

    [HttpDelete("{id:guid}/photo")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> RemovePhoto(Guid id, CancellationToken ct) =>
        Ok(await _service.RemovePhotoAsync(id, ct));

    // Link/unlink the student's own user account (drives the own-record scope).
    [HttpPut("{id:guid}/user")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Write)]
    public async Task<ActionResult<StudentResponseDto>> SetUser(
        Guid id,
        [FromBody] LinkUserDto request,
        CancellationToken ct) =>
        Ok(await _service.SetUserAsync(id, request.UserId, ct));
}
