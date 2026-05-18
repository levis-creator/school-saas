using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Tenancy;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IIdentityService _service;
    private readonly IInvitationAcceptor _invitationAcceptor;

    public AuthController(IIdentityService service, IInvitationAcceptor invitationAcceptor)
    {
        _service = service;
        _invitationAcceptor = invitationAcceptor;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken ct)
    {
        var school = HttpContext.Items["CurrentSchool"] as ResolvedSchool;
        if (school is null)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "School not resolved",
                detail: "Login must be performed on a school subdomain.");
        }

        var response = await _service.LoginAsync(request, school.Id, ct);
        return Ok(response);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<LoginResponseDto>> Refresh(
        [FromBody] RefreshRequestDto request,
        CancellationToken ct)
    {
        var school = HttpContext.Items["CurrentSchool"] as ResolvedSchool;
        if (school is null)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "School not resolved",
                detail: "Refresh must be performed on a school subdomain.");
        }

        var response = await _service.RefreshAsync(request.RefreshToken, school.Id, ct);
        return Ok(response);
    }

    // SubdomainMatch is intentionally omitted here (unlike other school-scheme
    // endpoints). Switching schools means the caller's current JWT is bound to
    // school A while requesting a token for school B — by construction the
    // request can arrive on either subdomain, so we validate membership at the
    // service layer instead of via the SubdomainMatch policy.
    [HttpPost("switch-school")]
    [Authorize(AuthenticationSchemes = SomaAuthSchemes.School)]
    public async Task<ActionResult<LoginResponseDto>> SwitchSchool(
        [FromBody] SwitchSchoolRequestDto request,
        CancellationToken ct)
    {
        var userIdRaw = User.FindFirstValue(SomaJwtClaims.Sub);
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            return Unauthorized();
        }

        var response = await _service.SwitchSchoolAsync(userId, request.SchoolId, ct);
        return Ok(response);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequestDto request, CancellationToken ct)
    {
        await _service.LogoutAsync(request.RefreshToken, ct);
        return NoContent();
    }

    [HttpPost("accept-invite")]
    public async Task<ActionResult<LoginResponseDto>> AcceptInvite(
        [FromBody] AcceptInviteDto request,
        CancellationToken ct)
    {
        var school = HttpContext.Items["CurrentSchool"] as ResolvedSchool;
        if (school is null)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "School not resolved",
                detail: "Invitations must be accepted on the inviting school subdomain.");
        }

        var response = await _invitationAcceptor.AcceptAsync(request, school.Id, ct);
        return Ok(response);
    }
}
