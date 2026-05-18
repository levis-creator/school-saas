using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Dtos;
using Soma.Common.Features;
using Soma.Modules.Fees.Dtos;
using Soma.Modules.Fees.Permissions;
using Soma.Modules.Fees.Services;

namespace Soma.Modules.Fees.Controllers;

[ApiController]
[Route("fees")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Fees)]
public sealed class FeesController : ControllerBase
{
    private readonly IFeesService _service;

    public FeesController(IFeesService service)
    {
        _service = service;
    }

    [HttpPost("structures")]
    [Authorize(Policy = "Permission:" + FeesPermissions.Write)]
    public async Task<ActionResult<FeeStructureResponseDto>> CreateStructure(
        [FromBody] CreateFeeStructureDto request,
        CancellationToken ct)
    {
        var created = await _service.CreateStructureAsync(request, ct);
        return CreatedAtAction(nameof(GetStructure), new { id = created.Id }, created);
    }

    [HttpGet("structures")]
    [Authorize(Policy = "Permission:" + FeesPermissions.Read)]
    public Task<PaginatedResponse<FeeStructureResponseDto>> ListStructures(
        [FromQuery] PaginationDto pagination,
        CancellationToken ct) =>
        _service.ListStructuresAsync(pagination, ct);

    [HttpGet("structures/{id:guid}")]
    [Authorize(Policy = "Permission:" + FeesPermissions.Read)]
    public async Task<ActionResult<FeeStructureResponseDto>> GetStructure(Guid id, CancellationToken ct)
    {
        var s = await _service.GetStructureAsync(id, ct);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost("assignments")]
    [Authorize(Policy = "Permission:" + FeesPermissions.Write)]
    public async Task<ActionResult<FeeAssignmentResponseDto>> Assign(
        [FromBody] AssignFeeDto request,
        CancellationToken ct)
    {
        var created = await _service.AssignAsync(request, ct);
        return CreatedAtAction(nameof(GetAssignment), new { id = created.Id }, created);
    }

    [HttpGet("assignments/{id:guid}")]
    [Authorize(Policy = "Permission:" + FeesPermissions.Read)]
    public async Task<ActionResult<FeeAssignmentResponseDto>> GetAssignment(Guid id, CancellationToken ct)
    {
        var a = await _service.GetAssignmentAsync(id, ct);
        return a is null ? NotFound() : Ok(a);
    }

    [HttpPost("assignments/{id:guid}/mpesa/stk-push")]
    [Authorize(Policy = "Permission:" + FeesPermissions.MpesaInitiate)]
    public async Task<ActionResult<MpesaInitiationResponseDto>> InitiateMpesa(
        Guid id,
        [FromBody] InitiateMpesaDto request,
        CancellationToken ct) =>
        Ok(await _service.InitiateMpesaAsync(id, request, ct));
}
