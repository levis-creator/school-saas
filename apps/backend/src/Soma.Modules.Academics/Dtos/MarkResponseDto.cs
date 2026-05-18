using Soma.Modules.Academics.Entities;

namespace Soma.Modules.Academics.Dtos;

public sealed record MarkResponseDto(
    Guid Id,
    Guid StudentId,
    string Subject,
    decimal Score,
    decimal MaxScore,
    string? Grade,
    int? Position)
{
    public static MarkResponseDto From(Mark m) => new(
        m.Id, m.StudentId, m.Subject, m.Score, m.MaxScore, m.Grade, m.Position);
}
