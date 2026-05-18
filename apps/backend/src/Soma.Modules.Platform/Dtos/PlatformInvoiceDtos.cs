using Soma.Modules.Billing.Entities;

namespace Soma.Modules.Platform.Dtos;

// Platform-side projection of a BillingInvoice — joins in school name +
// subdomain so a single list response is enough for the operator UI.
public sealed record PlatformInvoiceDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    string SchoolSubdomain,
    Guid SubscriptionId,
    string TierSlug,
    decimal AmountKes,
    DateOnly BillingPeriodStart,
    DateOnly BillingPeriodEnd,
    DateOnly DueDate,
    BillingInvoiceStatus Status,
    DateTimeOffset? PaidAt,
    string? MpesaReceiptNumber,
    DateTimeOffset CreatedAt);

public sealed record ListPlatformInvoicesQueryDto
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public BillingInvoiceStatus? Status { get; init; }
    public Guid? SchoolId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

public sealed record MarkInvoicePaidDto(
    string Reason,
    string? Reference);

public sealed record VoidInvoiceDto(string Reason);
