using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Modules.Attendance.Dtos;
using Soma.Modules.Attendance.Permissions;
using Soma.Modules.Attendance.Services;

namespace Soma.Modules.Attendance.Controllers;

[ApiController]
[Route("attendance")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Attendance)]
public sealed class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _service;

    public AttendanceController(IAttendanceService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Policy = "Permission:" + AttendancePermissions.Write)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> Mark(
        [FromBody] MarkAttendanceDto request,
        CancellationToken ct) =>
        Ok(await _service.MarkAsync(request, ct));

    [HttpGet("classes/{classId:guid}/{date}")]
    [Authorize(Policy = "Permission:" + AttendancePermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> ListClassDay(
        Guid classId,
        DateOnly date,
        CancellationToken ct) =>
        Ok(await _service.ListForClassDayAsync(classId, date, ct));

    [HttpGet("students/{studentId:guid}")]
    [Authorize(Policy = "Permission:" + AttendancePermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> ListStudent(
        Guid studentId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct) =>
        Ok(await _service.ListForStudentRangeAsync(studentId, from, to, ct));
}
