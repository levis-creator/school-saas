using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Modules.Billing.Dtos;
using Soma.Modules.Billing.Permissions;
using Soma.Modules.Billing.Services;

namespace Soma.Modules.Billing.Controllers;

// Billing endpoints are NOT feature-gated — a school must always be able to
// renew/upgrade even if their current tier excludes everything else.
[ApiController]
[Route("billing")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
public sealed class BillingController : ControllerBase
{
    private readonly IBillingService _service;

    public BillingController(IBillingService service)
    {
        _service = service;
    }

    [HttpGet("subscription")]
    [Authorize(Policy = "Permission:" + BillingPermissions.Read)]
    public async Task<ActionResult<SubscriptionStateDto>> GetSubscription(CancellationToken ct) =>
        Ok(await _service.GetCurrentAsync(ct));

    [HttpPost("subscription/change-tier")]
    [Authorize(Policy = "Permission:" + BillingPermissions.Manage)]
    public async Task<ActionResult<SubscriptionStateDto>> ChangeTier(
        [FromBody] ChangeTierDto request,
        CancellationToken ct) =>
        Ok(await _service.ChangeTierAsync(request, ct));

    [HttpGet("invoices")]
    [Authorize(Policy = "Permission:" + BillingPermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<BillingInvoiceDto>>> ListInvoices(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await _service.ListInvoicesAsync(page, pageSize, ct));

    [HttpPost("invoices/renew")]
    [Authorize(Policy = "Permission:" + BillingPermissions.Manage)]
    public async Task<ActionResult<BillingInvoiceDto>> Renew(CancellationToken ct) =>
        Ok(await _service.IssueRenewalInvoiceAsync(ct));
}
