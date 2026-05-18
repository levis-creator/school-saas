using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Soma.Modules.Fees.Mpesa;
using Soma.Modules.Fees.Services;

namespace Soma.Modules.Fees.Controllers;

// Anonymous endpoint hit by Safaricom Daraja. The contract per §11 of prompt.md:
//   - Always return 200 OK with ResultCode 0 (even on errors; otherwise Daraja
//     retries indefinitely and we corrupt our reconciliation state)
//   - Idempotent on CheckoutRequestID — duplicate callbacks are no-ops
//   - Body is { "Body": { "stkCallback": { ... } } }
[ApiController]
[Route("mpesa/callback")]
[AllowAnonymous]
public sealed class MpesaCallbackController : ControllerBase
{
    private readonly IMpesaCallbackHandler _handler;
    private readonly ILogger<MpesaCallbackController> _logger;

    public MpesaCallbackController(IMpesaCallbackHandler handler, ILogger<MpesaCallbackController> logger)
    {
        _handler = handler;
        _logger = logger;
    }

    [HttpPost("stk")]
    public async Task<IActionResult> StkCallback([FromBody] MpesaCallbackDto callback, CancellationToken ct)
    {
        try
        {
            await _handler.HandleAsync(callback, ct);
        }
        catch (Exception ex)
        {
            // Swallow the exception and still return success to Daraja —
            // logging it for our own reconciliation. Retries from Safaricom
            // would otherwise loop while we are fixing the issue.
            _logger.LogError(ex, "M-Pesa STK callback handler threw for {CheckoutRequestId}",
                callback.Body?.StkCallback?.CheckoutRequestID);
        }

        return Ok(new { ResultCode = 0, ResultDesc = "Accepted" });
    }
}
