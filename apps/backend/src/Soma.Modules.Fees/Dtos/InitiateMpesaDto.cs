namespace Soma.Modules.Fees.Dtos;

public sealed record InitiateMpesaDto(
    string PhoneNumber,
    decimal AmountKes);

public sealed record MpesaInitiationResponseDto(
    string CheckoutRequestId,
    string MerchantRequestId,
    string Status);
