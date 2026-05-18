using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Dtos;

public sealed record FeeStructureResponseDto(
    Guid Id,
    string Name,
    string AcademicYear,
    decimal TotalKes,
    bool IsActive,
    IReadOnlyList<FeeStructureItemDto> Items)
{
    public static FeeStructureResponseDto From(FeeStructure s, IEnumerable<FeeStructureItem> items) => new(
        s.Id, s.Name, s.AcademicYear, s.TotalKes, s.IsActive,
        items.Select(i => new FeeStructureItemDto(i.Name, i.AmountKes)).ToArray());
}
