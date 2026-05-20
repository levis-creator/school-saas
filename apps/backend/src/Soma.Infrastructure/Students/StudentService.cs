using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Services;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;
using Soma.Modules.Students.Services;

namespace Soma.Infrastructure.Students;

public sealed class StudentService : IStudentService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IAuditService _audit;
    private readonly ITierCapacityService _capacity;

    public StudentService(SomaDbContext db, ICurrentSchool currentSchool, IAuditService audit, ITierCapacityService capacity)
    {
        _db = db;
        _currentSchool = currentSchool;
        _audit = audit;
        _capacity = capacity;
    }

    public async Task<PaginatedResponse<StudentListItemDto>> ListAsync(
        PaginationDto pagination,
        string? search,
        Guid? classId,
        CancellationToken ct = default)
    {
        EnsureTenant();

        var query = _db.Students.AsQueryable();
        if (classId is not null)
        {
            query = query.Where(s => s.CurrentClassId == classId);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.FirstName, pattern)
                || EF.Functions.ILike(s.LastName, pattern)
                || EF.Functions.ILike(s.AdmissionNumber, pattern));
        }

        var page = Math.Max(1, pagination.Page);
        var size = Math.Clamp(pagination.PageSize, 1, 200);
        var total = await query.CountAsync(ct);

        // Single round trip — join the class name without a navigation property
        // so the projection stays N+1-safe.
        var items = await query
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Skip((page - 1) * size).Take(size)
            .GroupJoin(_db.Classes, s => s.CurrentClassId, c => (Guid?)c.Id, (s, classes) => new { Student = s, Classes = classes })
            .SelectMany(x => x.Classes.DefaultIfEmpty(), (x, c) => new StudentListItemDto(
                x.Student.Id,
                x.Student.AdmissionNumber,
                x.Student.FirstName,
                x.Student.LastName,
                x.Student.Gender,
                x.Student.Status,
                x.Student.CurrentClassId,
                c == null ? null : c.Name))
            .ToListAsync(ct);

        return new PaginatedResponse<StudentListItemDto>(items, page, size, total);
    }

    public async Task<IReadOnlyList<ClassListItemDto>> ListClassesAsync(CancellationToken ct = default)
    {
        EnsureTenant();
        return await _db.Classes
            .OrderBy(c => c.Level).ThenBy(c => c.Name)
            .Select(c => new ClassListItemDto(c.Id, c.Name, c.Level, c.AcademicYear))
            .ToListAsync(ct);
    }

    public async Task<StudentResponseDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);
        return student is null ? null : StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> CreateAsync(CreateStudentDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;

        // Hard cap from the school's subscription tier. Runs BEFORE the
        // admission-uniqueness check because hitting the cap is the more
        // common rejection in steady state, and the error is more actionable.
        await _capacity.EnsureCanAddStudentAsync(schoolId, ct);

        var admissionTaken = await _db.Students
            .AnyAsync(s => s.AdmissionNumber == request.AdmissionNumber, ct);
        if (admissionTaken)
        {
            throw new ConflictException(
                $"Admission number '{request.AdmissionNumber}' is already in use at this school.");
        }

        if (request.CurrentClassId is { } classId)
        {
            var classExists = await _db.Classes.AnyAsync(c => c.Id == classId, ct);
            if (!classExists)
            {
                throw new NotFoundException("class_not_found",
                    $"Class '{classId}' does not exist at this school.");
            }
        }

        var student = new Student
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            AdmissionNumber = request.AdmissionNumber,
            FirstName = request.FirstName,
            LastName = request.LastName,
            MiddleName = request.MiddleName,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Status = StudentStatus.Active,
            CurrentClassId = request.CurrentClassId,
        };
        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Student),
            entityId: student.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "student.created",
            ct: ct);

        return StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> UpdateAsync(Guid id, UpdateStudentDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        // Optimistic concurrency: caller asserts the version they read; if it
        // changed since, the update is rejected with 409 via the exception
        // middleware's ConflictException mapping.
        if (student.Xmin != request.Xmin)
        {
            throw new ConflictException("Student was modified by another user; reload before retrying.");
        }

        // Reactivation gate: if the operator is flipping a non-Active student
        // back to Active, the school must have headroom under the tier cap.
        // Pure rename/regrade/etc. updates skip this check.
        if (student.Status != StudentStatus.Active && request.Status == StudentStatus.Active)
        {
            await _capacity.EnsureCanAddStudentAsync(_currentSchool.Id, ct);
        }

        student.FirstName = request.FirstName;
        student.LastName = request.LastName;
        student.MiddleName = request.MiddleName;
        student.DateOfBirth = request.DateOfBirth;
        student.Gender = request.Gender;
        student.Status = request.Status;

        await _db.SaveChangesAsync(ct);
        return StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> TransferAsync(Guid id, TransferStudentDto request, CancellationToken ct = default)
    {
        EnsureTenant();

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        if (student.Xmin != request.Xmin)
        {
            throw new ConflictException("Student was modified by another user; reload before retrying.");
        }

        var classExists = await _db.Classes.AnyAsync(c => c.Id == request.TargetClassId, ct);
        if (!classExists)
        {
            throw new NotFoundException("class_not_found",
                $"Class '{request.TargetClassId}' does not exist at this school.");
        }

        var previousClassId = student.CurrentClassId;
        student.CurrentClassId = request.TargetClassId;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Student),
            entityId: student.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "student.transferred",
            beforeJson: $"{{\"class_id\":\"{previousClassId}\"}}",
            afterJson: $"{{\"class_id\":\"{request.TargetClassId}\"}}",
            ct: ct);

        return StudentResponseDto.From(student);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        _db.Students.Remove(student); // soft-delete via interceptor
        await _db.SaveChangesAsync(ct);
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
