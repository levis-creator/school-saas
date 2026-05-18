using Soma.Modules.Academics.Dtos;

namespace Soma.Modules.Academics.Services;

public interface IAcademicsService
{
    Task<ExamResponseDto> CreateExamAsync(CreateExamDto request, CancellationToken ct = default);

    Task<ExamResponseDto?> GetExamAsync(Guid examId, CancellationToken ct = default);

    Task<IReadOnlyList<MarkResponseDto>> EntryMarksAsync(Guid examId, MarksEntryDto request, CancellationToken ct = default);

    Task<IReadOnlyList<MarkResponseDto>> ListMarksAsync(Guid examId, Guid? studentId, CancellationToken ct = default);

    Task<ReportCardJobResponseDto> EnqueueReportCardAsync(Guid examId, Guid studentId, CancellationToken ct = default);

    Task<ReportCardLinkDto?> GetReportCardUrlAsync(Guid examId, Guid studentId, CancellationToken ct = default);
}
