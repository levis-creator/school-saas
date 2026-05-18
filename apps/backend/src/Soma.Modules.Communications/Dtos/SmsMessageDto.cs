using Soma.Modules.Communications.Entities;

namespace Soma.Modules.Communications.Dtos;

public sealed record SmsMessageDto(
    Guid Id,
    string Recipient,
    string TemplateCode,
    string Body,
    SmsStatus Status,
    string Provider,
    string? ProviderMessageId,
    DateTimeOffset? SentAt,
    DateTimeOffset? DeliveredAt,
    string? FailureReason)
{
    public static SmsMessageDto From(SmsMessage m) => new(
        m.Id, m.Recipient, m.TemplateCode, m.Body, m.Status, m.Provider,
        m.ProviderMessageId, m.SentAt, m.DeliveredAt, m.FailureReason);
}
