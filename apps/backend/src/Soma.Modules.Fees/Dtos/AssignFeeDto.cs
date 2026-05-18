namespace Soma.Modules.Fees.Dtos;

public sealed record AssignFeeDto(
    Guid StudentId,
    Guid FeeStructureId,
    DateOnly DueDate);
