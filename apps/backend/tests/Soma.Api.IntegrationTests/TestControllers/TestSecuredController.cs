using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Common.Permissions;

namespace Soma.Api.IntegrationTests.TestControllers;

// Endpoints exercised by PolicyTests to verify the stacked-[Authorize]
// behaviour for Permission and Feature policies. Lives in the test assembly
// and is loaded via AddApplicationPart so it never ships with the API.
[ApiController]
[Route("test")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
public sealed class TestSecuredController : ControllerBase
{
    [HttpGet("permission/fees-read")]
    [Authorize(Policy = "Permission:" + SomaPermissions.FeesRead)]
    public IActionResult RequiresFeesRead() => Ok(new { ok = true });

    [HttpGet("permission/students-delete")]
    [Authorize(Policy = "Permission:" + SomaPermissions.StudentsDelete)]
    public IActionResult RequiresStudentsDelete() => Ok(new { ok = true });

    [HttpGet("feature/reports")]
    [Authorize(Policy = "Feature:" + SomaFeatures.Reports)]
    public IActionResult RequiresReportsFeature() => Ok(new { ok = true });

    [HttpGet("feature/analytics")]
    [Authorize(Policy = "Feature:" + SomaFeatures.Analytics)]
    public IActionResult RequiresAnalyticsFeature() => Ok(new { ok = true });
}
