using Soma.Common.Abstractions;

namespace Soma.Modules.Communications.Entities;

public class SmsMessage : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string Recipient { get; set; } = null!;
    public string TemplateCode { get; set; } = null!;
    public string Body { get; set; } = null!;
    public SmsStatus Status { get; set; }
    public string Provider { get; set; } = null!;
    public string? ProviderMessageId { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
