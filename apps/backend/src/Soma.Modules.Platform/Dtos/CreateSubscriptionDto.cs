using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Platform.Dtos;

// Used by platform admins to onboard a school onto a tier. PeriodDays is the
// length of the first billing window from StartedAt; null means "no end date"
// (set by the platform for indefinite plans).
public sealed record CreateSubscriptionDto(
    Guid SchoolId,
    string TierSlug,
    SubscriptionStatus Status,
    int? PeriodDays);
