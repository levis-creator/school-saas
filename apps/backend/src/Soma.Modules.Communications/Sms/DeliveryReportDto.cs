namespace Soma.Modules.Communications.Sms;

// Africa's Talking POSTs delivery reports here. Idempotent on
// ProviderMessageId — same id may arrive multiple times.
public sealed record DeliveryReportDto(
    string Id,           // provider message id (Africa's Talking "id")
    string Status,       // "Success", "Failed", "Rejected", "Buffered"
    string? FailureReason,
    DateTimeOffset? DeliveredAt);
