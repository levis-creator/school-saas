using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Platform.Dtos;

public sealed record PlatformSubscriptionDto(
    Guid Id,
    Guid SchoolId,
    string SchoolSubdomain,
    string SchoolName,
    string TierSlug,
    string TierName,
    decimal MonthlyPriceKes,
    SubscriptionStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? CurrentPeriodEndsAt,
    DateTimeOffset? CancelledAt,
    // Number of invoices in Open or Overdue state — surfaced inline so the
    // list view can flag "needs collection" rows without an N+1 round trip.
    int OpenInvoicesCount);

// Returned by GET /platform/schools/{id}/subscription. Bundles the
// subscription view with the school's most recent invoices so the
// school-detail Subscription tab fills in one round trip.
public sealed record PlatformSchoolSubscriptionDto(
    PlatformSubscriptionDto Subscription,
    IReadOnlyList<PlatformInvoiceDto> RecentInvoices);
