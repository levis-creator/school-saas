using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Billing.Dtos;

public sealed record SubscriptionStateDto(
    Guid SubscriptionId,
    string TierSlug,
    string TierName,
    decimal MonthlyPriceKes,
    SubscriptionStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? CurrentPeriodEndsAt,
    IReadOnlyList<string> Features);
