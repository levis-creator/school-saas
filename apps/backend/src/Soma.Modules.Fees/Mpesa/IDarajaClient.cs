namespace Soma.Modules.Fees.Mpesa;

// Thin abstraction over Safaricom's Daraja API. Real implementation lives in
// Soma.Infrastructure.Mpesa.DarajaClient; tests inject a fake that returns
// canned CheckoutRequestIDs without hitting the network.
public interface IDarajaClient
{
    Task<StkPushResponse> StkPushAsync(StkPushRequest request, CancellationToken ct = default);
}

public sealed record StkPushRequest(
    Guid SchoolId,
    string PhoneNumber,
    decimal AmountKes,
    string AccountReference,
    string Description);

public sealed record StkPushResponse(
    string CheckoutRequestId,
    string MerchantRequestId,
    string ResponseCode,
    string ResponseDescription);
