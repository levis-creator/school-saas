using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Dtos.Public;

public sealed record SubscriptionTierDto(
    string Slug,
    string Name,
    decimal MonthlyPriceKes,
    IReadOnlyList<string> Features,
    int SortOrder,
    bool IsActive,
    int? MaxStudents,
    int? MaxStaff)
{
    public static SubscriptionTierDto From(SubscriptionTier t) => new(
        t.Slug, t.Name, t.MonthlyPriceKes, t.Features, t.SortOrder, t.IsActive, t.MaxStudents, t.MaxStaff);
}
