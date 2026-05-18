using Soma.Modules.Academics.Entities;

namespace Soma.Modules.Academics.Dtos;

public sealed record CreateExamDto(
    Guid ClassId,
    string Name,
    string AcademicYear,
    string Term,
    DateOnly ExamDate,
    GradingSystem GradingSystem);
