namespace Soma.Modules.Fees.Mpesa;

// Mirrors Safaricom's STK Push callback payload. Daraja retries this endpoint
// multiple times on the same CheckoutRequestID, so the handler MUST be
// idempotent and MUST always return ResultCode: 0 per §11 of prompt.md.
public sealed record MpesaCallbackDto(MpesaCallbackBody Body);

public sealed record MpesaCallbackBody(MpesaStkCallback StkCallback);

public sealed record MpesaStkCallback(
    string MerchantRequestID,
    string CheckoutRequestID,
    int ResultCode,
    string ResultDesc,
    MpesaCallbackMetadata? CallbackMetadata);

public sealed record MpesaCallbackMetadata(IReadOnlyList<MpesaCallbackItem> Item);

public sealed record MpesaCallbackItem(string Name, object? Value);
