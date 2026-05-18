namespace Soma.Modules.Platform.Dtos;

// Admin-side view of a tier. Mirrors SubscriptionTierDto (the read-only DTO
// the subscription dialog already uses) but also surfaces SortOrder so the
// management UI can render the catalog in the same order it ships to clients.
public sealed record PlatformTierDto(
    Guid Id,
    string Slug,
    string Name,
    decimal MonthlyPriceKes,
    IReadOnlyList<string> Features,
    int SortOrder,
    bool IsActive,
    // null on both = unlimited. Enforced at student/staff creation +
    // reactivation by TierCapacityService.
    int? MaxStudents,
    int? MaxStaff,
    // Live count of schools attached to this tier (Trial + Active + PastDue).
    // Cancelled/Suspended don't contribute. Drives the deactivate-warning UI.
    int SchoolsCount);

public sealed record CreateTierDto(
    string Slug,
    string Name,
    decimal MonthlyPriceKes,
    IReadOnlyList<string> Features,
    int SortOrder,
    bool IsActive,
    int? MaxStudents,
    int? MaxStaff);

// Slug is immutable post-create (it's the public-facing identifier used by the
// pricing page and the create-subscription dialog), so it's not included here.
public sealed record UpdateTierDto(
    string Name,
    decimal MonthlyPriceKes,
    IReadOnlyList<string> Features,
    int SortOrder,
    int? MaxStudents,
    int? MaxStaff);
