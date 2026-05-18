using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Dtos;
using Soma.Common.Permissions;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("platform/invoices")]
public sealed class PlatformInvoicesController : ControllerBase
{
    private readonly IPlatformInvoiceService _service;

    public PlatformInvoicesController(IPlatformInvoiceService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.InvoicesRead)]
    public Task<PaginatedResponse<PlatformInvoiceDto>> List(
        [FromQuery] ListPlatformInvoicesQueryDto query,
        CancellationToken ct) =>
        _service.ListAsync(query, ct);

    [HttpPost("{id:guid}/mark-paid")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.InvoicesWrite)]
    public Task<PlatformInvoiceDto> MarkPaid(
        Guid id,
        [FromBody] MarkInvoicePaidDto request,
        CancellationToken ct) =>
        _service.MarkPaidAsync(id, request, ct);

    [HttpPost("{id:guid}/void")]
    [Authorize(Policy = "PlatformPermission:" + PlatformPermissions.InvoicesWrite)]
    public Task<PlatformInvoiceDto> Void(
        Guid id,
        [FromBody] VoidInvoiceDto request,
        CancellationToken ct) =>
        _service.VoidAsync(id, request, ct);
}
