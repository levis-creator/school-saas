using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Dtos;

public sealed record FeeAssignmentResponseDto(
    Guid Id,
    Guid StudentId,
    Guid FeeStructureId,
    decimal TotalKes,
    decimal PaidKes,
    decimal OutstandingKes,
    FeeAssignmentStatus Status,
    DateOnly DueDate)
{
    public static FeeAssignmentResponseDto From(FeeAssignment a) => new(
        a.Id, a.StudentId, a.FeeStructureId,
        a.TotalKes, a.PaidKes, a.OutstandingKes,
        a.Status, a.DueDate);
}
