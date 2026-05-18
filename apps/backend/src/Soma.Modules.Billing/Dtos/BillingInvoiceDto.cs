using Soma.Modules.Billing.Entities;

namespace Soma.Modules.Billing.Dtos;

public sealed record BillingInvoiceDto(
    Guid Id,
    string TierSlug,
    decimal AmountKes,
    DateOnly BillingPeriodStart,
    DateOnly BillingPeriodEnd,
    DateOnly DueDate,
    BillingInvoiceStatus Status,
    DateTimeOffset? PaidAt,
    string? MpesaReceiptNumber)
{
    public static BillingInvoiceDto From(BillingInvoice i) => new(
        i.Id, i.TierSlug, i.AmountKes,
        i.BillingPeriodStart, i.BillingPeriodEnd, i.DueDate,
        i.Status, i.PaidAt, i.MpesaReceiptNumber);
}
