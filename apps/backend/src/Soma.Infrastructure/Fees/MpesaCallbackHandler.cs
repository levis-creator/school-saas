using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Fees.Entities;
using Soma.Modules.Fees.Mpesa;
using Soma.Modules.Fees.Services;

namespace Soma.Infrastructure.Fees;

// Handles Safaricom STK Push callbacks. Idempotent on CheckoutRequestID
// (UNIQUE in DB) so duplicate POSTs from Daraja's retry logic no-op rather
// than double-applying payments (§11).
public sealed class MpesaCallbackHandler : IMpesaCallbackHandler
{
    private readonly SomaDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<MpesaCallbackHandler> _logger;

    public MpesaCallbackHandler(SomaDbContext db, IClock clock, ILogger<MpesaCallbackHandler> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task HandleAsync(MpesaCallbackDto callback, CancellationToken ct = default)
    {
        var stk = callback.Body?.StkCallback
            ?? throw new InvalidOperationException("Callback body missing stkCallback envelope.");

        // No JWT, no tenant — locate the checkout row by Daraja's primary key.
        // IgnoreQueryFilters is required because there is no current school in
        // scope at this point.
        var checkout = await _db.MpesaCheckoutRequests
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.CheckoutRequestId == stk.CheckoutRequestID, ct);

        if (checkout is null)
        {
            _logger.LogWarning("Unmatched M-Pesa callback for {CheckoutRequestId}; nothing to reconcile.",
                stk.CheckoutRequestID);
            return;
        }

        // Already terminal — duplicate callback. Safaricom retries the same
        // CheckoutRequestID; the UNIQUE constraint + this guard make us idempotent.
        if (checkout.Status != MpesaCheckoutStatus.Initiated)
        {
            _logger.LogInformation("Duplicate M-Pesa callback for {CheckoutRequestId} (already {Status}); no-op.",
                stk.CheckoutRequestID, checkout.Status);
            return;
        }

        checkout.ResultCode = stk.ResultCode.ToString();
        checkout.ResultDescription = stk.ResultDesc;
        checkout.ResolvedAt = _clock.UtcNow;

        if (stk.ResultCode == 0)
        {
            checkout.Status = MpesaCheckoutStatus.Succeeded;
            checkout.MpesaReceiptNumber = ExtractReceiptNumber(stk.CallbackMetadata);
            await ApplyPaymentAsync(checkout, ct);
        }
        else
        {
            checkout.Status = MapFailureStatus(stk.ResultCode);
        }

        await _db.SaveChangesAsync(ct);
    }

    private static MpesaCheckoutStatus MapFailureStatus(int resultCode) => resultCode switch
    {
        1032 => MpesaCheckoutStatus.Cancelled,  // User cancelled on phone
        1037 => MpesaCheckoutStatus.Timeout,    // DS timeout
        _    => MpesaCheckoutStatus.Failed,
    };

    private async Task ApplyPaymentAsync(MpesaCheckoutRequest checkout, CancellationToken ct)
    {
        var assignment = await _db.FeeAssignments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.Id == checkout.FeeAssignmentId && a.SchoolId == checkout.SchoolId, ct);

        if (assignment is null)
        {
            _logger.LogWarning("M-Pesa callback {CheckoutRequestId} settled but assignment {AssignmentId} is missing.",
                checkout.CheckoutRequestId, checkout.FeeAssignmentId);
            return;
        }

        _db.Payments.Add(new Payment
        {
            Id = Guid.CreateVersion7(),
            SchoolId = checkout.SchoolId,
            FeeAssignmentId = assignment.Id,
            AmountKes = checkout.AmountKes,
            Channel = PaymentChannel.MpesaStkPush,
            ExternalReference = checkout.MpesaReceiptNumber,
            PaidAt = _clock.UtcNow,
            CreatedAt = _clock.UtcNow,
        });

        assignment.PaidKes += checkout.AmountKes;
        assignment.Status = assignment.PaidKes >= assignment.TotalKes
            ? FeeAssignmentStatus.Paid
            : FeeAssignmentStatus.PartiallyPaid;
    }

    private static string? ExtractReceiptNumber(MpesaCallbackMetadata? metadata)
    {
        if (metadata is null)
        {
            return null;
        }
        var item = metadata.Item.FirstOrDefault(i => i.Name == "MpesaReceiptNumber");
        return item?.Value?.ToString();
    }
}
