using Soma.Modules.Fees.Mpesa;

namespace Soma.Infrastructure.Fees;

// Dev / test fallback: returns a deterministic-looking CheckoutRequestID
// without hitting Safaricom. Real production deployment swaps this for
// DarajaHttpClient which calls the Daraja sandbox / production endpoints with
// the encrypted per-school credentials (IDataProtector, see Phase 16).
public sealed class FakeDarajaClient : IDarajaClient
{
    public Task<StkPushResponse> StkPushAsync(StkPushRequest request, CancellationToken ct = default)
    {
        var checkoutRequestId = $"ws_CO_{Guid.NewGuid():N}".Substring(0, 25);
        var merchantRequestId = $"mr_{Guid.NewGuid():N}".Substring(0, 18);
        return Task.FromResult(new StkPushResponse(
            CheckoutRequestId: checkoutRequestId,
            MerchantRequestId: merchantRequestId,
            ResponseCode: "0",
            ResponseDescription: "Success. Request accepted for processing"));
    }
}
