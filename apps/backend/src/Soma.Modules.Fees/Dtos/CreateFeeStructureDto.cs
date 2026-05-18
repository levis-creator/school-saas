namespace Soma.Modules.Fees.Dtos;

public sealed record CreateFeeStructureDto(
    string Name,
    string AcademicYear,
    IReadOnlyList<FeeStructureItemDto> Items);

public sealed record FeeStructureItemDto(string Name, decimal AmountKes);
