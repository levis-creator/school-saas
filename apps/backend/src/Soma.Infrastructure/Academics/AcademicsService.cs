using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Storage;
using Soma.Modules.Academics.Dtos;
using Soma.Modules.Academics.Entities;
using Soma.Modules.Academics.Grading;
using Soma.Modules.Academics.Services;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;

namespace Soma.Infrastructure.Academics;

public sealed class AcademicsService : IAcademicsService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IClock _clock;
    private readonly IStorageService _storage;
    private readonly IAuditService _audit;

    public AcademicsService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        IClock clock,
        IStorageService storage,
        IAuditService audit)
    {
        _db = db;
        _currentSchool = currentSchool;
        _clock = clock;
        _storage = storage;
        _audit = audit;
    }

    public async Task<ExamResponseDto> CreateExamAsync(CreateExamDto request, CancellationToken ct = default)
    {
        EnsureTenant();

        var classExists = await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct);
        if (!classExists)
        {
            throw new NotFoundException("class_not_found", "Class not found in this school.");
        }

        var exam = new Exam
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _currentSchool.Id,
            ClassId = request.ClassId,
            Name = request.Name,
            AcademicYear = request.AcademicYear,
            Term = request.Term,
            ExamDate = request.ExamDate,
            GradingSystem = request.GradingSystem,
            Status = ExamStatus.Active,
        };
        _db.Exams.Add(exam);
        await _db.SaveChangesAsync(ct);

        return ExamResponseDto.From(exam);
    }

    public async Task<ExamResponseDto?> GetExamAsync(Guid examId, CancellationToken ct = default)
    {
        EnsureTenant();
        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == examId, ct);
        return exam is null ? null : ExamResponseDto.From(exam);
    }

    public async Task<IReadOnlyList<MarkResponseDto>> EntryMarksAsync(Guid examId, MarksEntryDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;

        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == examId, ct)
            ?? throw new NotFoundException("exam_not_found", "Exam not found.");

        // Upsert: load existing marks for the given (student, subject) keys
        // and update them in place; insert new ones.
        var keys = request.Marks.Select(m => new { m.StudentId, m.Subject }).ToHashSet();
        var existingByKey = (await _db.Marks
                .Where(m => m.ExamId == examId)
                .ToListAsync(ct))
            .Where(m => keys.Contains(new { m.StudentId, m.Subject }))
            .ToDictionary(m => (m.StudentId, m.Subject));

        var now = _clock.UtcNow;
        var saved = new List<Mark>();
        foreach (var entry in request.Marks)
        {
            if (existingByKey.TryGetValue((entry.StudentId, entry.Subject), out var mark))
            {
                mark.Score = entry.Score;
                mark.MaxScore = entry.MaxScore;
                mark.Grade = GradeFor(exam.GradingSystem, entry.Score, entry.MaxScore);
            }
            else
            {
                mark = new Mark
                {
                    Id = Guid.CreateVersion7(),
                    SchoolId = schoolId,
                    ExamId = examId,
                    StudentId = entry.StudentId,
                    Subject = entry.Subject,
                    Score = entry.Score,
                    MaxScore = entry.MaxScore,
                    Grade = GradeFor(exam.GradingSystem, entry.Score, entry.MaxScore),
                };
                _db.Marks.Add(mark);
            }
            saved.Add(mark);
        }
        await _db.SaveChangesAsync(ct);

        await RecalculatePositionsAsync(examId, ct);

        var refreshed = await _db.Marks
            .Where(m => m.ExamId == examId && saved.Select(s => s.Id).Contains(m.Id))
            .ToListAsync(ct);
        return refreshed.Select(MarkResponseDto.From).ToList();
    }

    public async Task<IReadOnlyList<MarkResponseDto>> ListMarksAsync(Guid examId, Guid? studentId, CancellationToken ct = default)
    {
        EnsureTenant();
        var query = _db.Marks.Where(m => m.ExamId == examId);
        if (studentId is not null)
        {
            query = query.Where(m => m.StudentId == studentId);
        }
        var rows = await query.OrderBy(m => m.Subject).ToListAsync(ct);
        return rows.Select(MarkResponseDto.From).ToList();
    }

    public async Task<ReportCardJobResponseDto> EnqueueReportCardAsync(Guid examId, Guid studentId, CancellationToken ct = default)
    {
        EnsureTenant();

        // Render synchronously here. In production this is routed through
        // Hangfire (BackgroundJob.Enqueue<ReportCardJob>(j => j.RunAsync(...))).
        // The job ID is the deterministic storage key so the GET endpoint can
        // locate the artifact.
        var key = await RenderAndStoreAsync(examId, studentId, ct);

        await _audit.LogAsync(
            entityType: "ReportCard",
            entityId: $"{examId}/{studentId}",
            action: AuditAction.BusinessEvent,
            code: "report_card.generated",
            ct: ct);

        return new ReportCardJobResponseDto(
            JobId: key,
            StatusUrl: $"/exams/{examId}/students/{studentId}/report-card");
    }

    public async Task<ReportCardLinkDto?> GetReportCardUrlAsync(Guid examId, Guid studentId, CancellationToken ct = default)
    {
        EnsureTenant();
        var key = BuildKey(_currentSchool.Id, examId, studentId);
        var ttl = TimeSpan.FromMinutes(15);
        var signed = await _storage.GetSignedUrlAsync(key, ttl, ct);
        return new ReportCardLinkDto(studentId, signed, _clock.UtcNow.Add(ttl));
    }

    private async Task<string> RenderAndStoreAsync(Guid examId, Guid studentId, CancellationToken ct)
    {
        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == examId, ct)
            ?? throw new NotFoundException("exam_not_found", "Exam not found.");

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        var class_ = await _db.Classes.FirstOrDefaultAsync(c => c.Id == exam.ClassId, ct);
        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == _currentSchool.Id, ct);

        var marks = await _db.Marks
            .Where(m => m.ExamId == examId && m.StudentId == studentId)
            .OrderBy(m => m.Subject)
            .ToListAsync(ct);

        var rows = marks.Select(m => new ReportCardSubjectRow(
            m.Subject, m.Score, m.MaxScore, m.Grade, m.Position)).ToList();

        var totalScore = marks.Sum(m => m.Score);
        var totalMax = marks.Sum(m => m.MaxScore);
        var mean = totalMax == 0 ? 0m : totalScore / totalMax * 100m;
        var overall = totalMax == 0 ? null : GradeFor(exam.GradingSystem, totalScore, totalMax);

        var payload = new ReportCardPayload(
            SchoolName: school?.Name ?? "School",
            ExamName: exam.Name,
            AcademicYear: exam.AcademicYear,
            Term: exam.Term,
            StudentName: $"{student.FirstName} {student.LastName}".Trim(),
            AdmissionNumber: student.AdmissionNumber,
            ClassName: class_?.Name ?? "—",
            Subjects: rows,
            TotalScore: totalScore,
            TotalMaxScore: totalMax,
            MeanScorePercentage: mean,
            OverallGrade: overall,
            GeneratedAt: _clock.UtcNow);

        var document = new ReportCardDocument(payload);
        using var pdfStream = new MemoryStream();
        document.GeneratePdf(pdfStream);
        pdfStream.Position = 0;

        var key = BuildKey(_currentSchool.Id, examId, studentId);
        await _storage.UploadAsync(new StorageUpload(key, pdfStream, "application/pdf"), ct);
        return key;
    }

    private async Task RecalculatePositionsAsync(Guid examId, CancellationToken ct)
    {
        var perSubject = await _db.Marks
            .Where(m => m.ExamId == examId)
            .ToListAsync(ct);

        foreach (var group in perSubject.GroupBy(m => m.Subject))
        {
            var ranked = group
                .OrderByDescending(m => m.MaxScore == 0 ? 0m : m.Score / m.MaxScore)
                .Select((m, idx) => (Mark: m, Position: idx + 1))
                .ToList();
            foreach (var r in ranked)
            {
                r.Mark.Position = r.Position;
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    private static string GradeFor(GradingSystem system, decimal score, decimal maxScore) =>
        system switch
        {
            GradingSystem.EightFourFour => EightFourFourGrader.Grade(score, maxScore),
            // CBC grading defers to Phase 9b — fall back to 8-4-4 for now.
            _ => EightFourFourGrader.Grade(score, maxScore),
        };

    private static string BuildKey(Guid schoolId, Guid examId, Guid studentId) =>
        $"report-cards/{schoolId}/{examId}/{studentId}.pdf";

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
