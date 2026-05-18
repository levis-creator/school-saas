using Soma.Common.Abstractions;

namespace Soma.Modules.Fees.Entities;

// One row per STK Push attempt. CheckoutRequestID is the Daraja idempotency key
// and is enforced as UNIQUE so duplicate callbacks no-op (§11 of prompt.md).
public class MpesaCheckoutRequest : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid FeeAssignmentId { get; set; }
    public string CheckoutRequestId { get; set; } = null!;
    public string MerchantRequestId { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public decimal AmountKes { get; set; }
    public MpesaCheckoutStatus Status { get; set; }
    public string? ResultCode { get; set; }
    public string? ResultDescription { get; set; }
    public string? MpesaReceiptNumber { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
