using Soma.Common.Abstractions;

namespace Soma.Modules.Fees.Entities;

public class Payment : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid FeeAssignmentId { get; set; }
    public decimal AmountKes { get; set; }
    public PaymentChannel Channel { get; set; }
    // MpesaReceiptNumber, BankTxnId, cheque number, etc. depending on channel.
    public string? ExternalReference { get; set; }
    public DateTimeOffset PaidAt { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
