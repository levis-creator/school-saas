namespace Soma.Modules.Platform.Dtos;

public sealed record SubscriptionTierDto(
    Guid Id,
    string Slug,
    string Name,
    decimal MonthlyPriceKes,
    IReadOnlyList<string> Features,
    bool IsActive,
    int? MaxStudents,
    int? MaxStaff);
