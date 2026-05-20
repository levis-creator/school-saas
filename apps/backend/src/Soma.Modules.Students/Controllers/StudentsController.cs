using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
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
    [Authorize(Policy = "Permission:" + StudentsPermissions.Read)]
    public Task<PaginatedResponse<StudentListItemDto>> List(
        [FromQuery] PaginationDto pagination,
        [FromQuery] string? search,
        [FromQuery] Guid? classId,
        CancellationToken ct) =>
        _service.ListAsync(pagination, search, classId, ct);

    // Read-only class list for filters/pickers. Route is unambiguous against
    // Get below because that one is constrained to a Guid.
    [HttpGet("classes")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Read)]
    public Task<IReadOnlyList<ClassListItemDto>> ListClasses(CancellationToken ct) =>
        _service.ListClassesAsync(ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Permission:" + StudentsPermissions.Read)]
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
}
