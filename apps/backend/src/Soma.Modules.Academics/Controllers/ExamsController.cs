using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Modules.Academics.Dtos;
using Soma.Modules.Academics.Permissions;
using Soma.Modules.Academics.Services;

namespace Soma.Modules.Academics.Controllers;

[ApiController]
[Route("exams")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Academics)]
public sealed class ExamsController : ControllerBase
{
    private readonly IAcademicsService _service;

    public ExamsController(IAcademicsService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.MarksWrite)]
    public async Task<ActionResult<ExamResponseDto>> Create(
        [FromBody] CreateExamDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateExamAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.StudentsRead)]
    public async Task<ActionResult<ExamResponseDto>> Get(Guid id, CancellationToken ct)
    {
        var exam = await _service.GetExamAsync(id, ct);
        return exam is null ? NotFound() : Ok(exam);
    }

    [HttpPost("{id:guid}/marks")]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.MarksWrite)]
    public async Task<ActionResult<IReadOnlyList<MarkResponseDto>>> EnterMarks(
        Guid id,
        [FromBody] MarksEntryDto request,
        CancellationToken ct) =>
        Ok(await _service.EntryMarksAsync(id, request, ct));

    [HttpGet("{id:guid}/marks")]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.StudentsRead)]
    public async Task<ActionResult<IReadOnlyList<MarkResponseDto>>> ListMarks(
        Guid id,
        [FromQuery] Guid? studentId,
        CancellationToken ct) =>
        Ok(await _service.ListMarksAsync(id, studentId, ct));

    [HttpPost("{id:guid}/students/{studentId:guid}/report-card")]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.ReportCardsGenerate)]
    public async Task<ActionResult<ReportCardJobResponseDto>> Generate(
        Guid id,
        Guid studentId,
        CancellationToken ct) =>
        Ok(await _service.EnqueueReportCardAsync(id, studentId, ct));

    [HttpGet("{id:guid}/students/{studentId:guid}/report-card")]
    [Authorize(Policy = "Permission:" + AcademicsPermissions.StudentsRead)]
    public async Task<ActionResult<ReportCardLinkDto>> GetReportCard(
        Guid id,
        Guid studentId,
        CancellationToken ct)
    {
        var link = await _service.GetReportCardUrlAsync(id, studentId, ct);
        return link is null ? NotFound() : Ok(link);
    }
}
