using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("me")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
public sealed class MeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            sub = User.FindFirstValue(SomaJwtClaims.Sub),
            school_id = User.FindFirstValue(SomaJwtClaims.SchoolId),
            role_slug = User.FindFirstValue(SomaJwtClaims.RoleSlug),
            permissions = User.FindAll(SomaJwtClaims.Permission).Select(c => c.Value).ToArray(),
            features = User.FindAll(SomaJwtClaims.Feature).Select(c => c.Value).ToArray(),
        });
    }
}
