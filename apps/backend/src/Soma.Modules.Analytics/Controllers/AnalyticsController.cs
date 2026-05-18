using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Modules.Analytics.Dtos;
using Soma.Modules.Analytics.Services;

namespace Soma.Modules.Analytics.Controllers;

// Pro-tier only — feature-gated at the controller level so a Starter/Growth
// school sees 402 Payment Required with X-Upgrade-Feature: feature:analytics
// before the action even runs.
[ApiController]
[Route("analytics")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Analytics)]
public sealed class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _service;

    public AnalyticsController(IAnalyticsService service)
    {
        _service = service;
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = "Permission:" + SomaPermissions.AnalyticsRead)]
    public async Task<ActionResult<AnalyticsDashboardDto>> GetDashboard(CancellationToken ct) =>
        Ok(await _service.GetDashboardAsync(ct));
}
