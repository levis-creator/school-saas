using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Modules.Timetable.Dtos;
using Soma.Modules.Timetable.Permissions;
using Soma.Modules.Timetable.Services;

namespace Soma.Modules.Timetable.Controllers;

[ApiController]
[Route("timetable")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Timetable)]
public sealed class TimetableController : ControllerBase
{
    private readonly ITimetableService _service;

    public TimetableController(ITimetableService service)
    {
        _service = service;
    }

    [HttpPost("slots")]
    [Authorize(Policy = "Permission:" + TimetablePermissions.Write)]
    public async Task<ActionResult<TimetableSlotDto>> Create(
        [FromBody] UpsertTimetableSlotDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(ListForClass), new { classId = created.ClassId }, created);
    }

    [HttpGet("classes/{classId:guid}")]
    [Authorize(Policy = "Permission:" + TimetablePermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> ListForClass(Guid classId, CancellationToken ct) =>
        Ok(await _service.ListForClassAsync(classId, ct));

    [HttpGet("teachers/{teacherUserId:guid}")]
    [Authorize(Policy = "Permission:" + TimetablePermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<TimetableSlotDto>>> ListForTeacher(Guid teacherUserId, CancellationToken ct) =>
        Ok(await _service.ListForTeacherAsync(teacherUserId, ct));

    [HttpDelete("slots/{id:guid}")]
    [Authorize(Policy = "Permission:" + TimetablePermissions.Write)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
