using Soma.Modules.Academics.Entities;

namespace Soma.Modules.Academics.Dtos;

public sealed record ExamResponseDto(
    Guid Id,
    Guid ClassId,
    string Name,
    string AcademicYear,
    string Term,
    DateOnly ExamDate,
    GradingSystem GradingSystem,
    ExamStatus Status)
{
    public static ExamResponseDto From(Exam e) => new(
        e.Id, e.ClassId, e.Name, e.AcademicYear, e.Term, e.ExamDate, e.GradingSystem, e.Status);
}
