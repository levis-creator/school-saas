using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Soma.Modules.Communications.Services;
using Soma.Modules.Communications.Sms;

namespace Soma.Modules.Communications.Controllers;

// Anonymous endpoint hit by Africa's Talking. Always returns 200 so AT does
// not retry indefinitely; the handler is idempotent on the provider's message
// id so duplicate deliveries are safe.
[ApiController]
[Route("sms/delivery-report")]
[AllowAnonymous]
public sealed class SmsDeliveryReportController : ControllerBase
{
    private readonly ICommunicationsService _service;
    private readonly ILogger<SmsDeliveryReportController> _logger;

    public SmsDeliveryReportController(ICommunicationsService service, ILogger<SmsDeliveryReportController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] DeliveryReportDto report, CancellationToken ct)
    {
        try
        {
            await _service.HandleDeliveryReportAsync(report, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS delivery report handler threw for {ProviderMessageId}", report.Id);
        }
        return Ok();
    }
}
