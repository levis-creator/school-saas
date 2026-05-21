using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Services;
using Soma.Infrastructure.Storage;
using Soma.Modules.Students.Dtos;
using Soma.Modules.Students.Entities;
using Soma.Modules.Students.Services;

namespace Soma.Infrastructure.Students;

public sealed class StudentService : IStudentService
{
    // Supported photo MIME types → file extension used for the storage key.
    private static readonly Dictionary<string, string> PhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
    };

    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IAuditService _audit;
    private readonly ITierCapacityService _capacity;
    private readonly IStorageService _storage;
    private readonly IStudentDataScope _scope;

    public StudentService(SomaDbContext db, ICurrentSchool currentSchool, IAuditService audit, ITierCapacityService capacity, IStorageService storage, IStudentDataScope scope)
    {
        _db = db;
        _currentSchool = currentSchool;
        _audit = audit;
        _capacity = capacity;
        _storage = storage;
        _scope = scope;
    }

    public async Task<PaginatedResponse<StudentListItemDto>> ListAsync(
        PaginationDto pagination,
        string? search,
        Guid? classId,
        CancellationToken ct = default)
    {
        EnsureTenant();

        // Data scope first: narrows the roster to what this user may see
        // (full roster, own children, or own record) before any other filter.
        var query = _scope.Filter(_db.Students);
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
        // Scoped lookup: out-of-scope students read as not-found (404) rather
        // than leaking existence to a parent/student.
        var student = await _scope.Filter(_db.Students).FirstOrDefaultAsync(s => s.Id == id, ct);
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

    public async Task<StudentResponseDto> SetPhotoAsync(Guid id, Stream content, string contentType, CancellationToken ct = default)
    {
        EnsureTenant();
        if (!PhotoExtensions.TryGetValue(contentType, out var ext))
        {
            throw new DomainException("unsupported_photo_type", "Photo must be a JPEG, PNG, or WebP image.");
        }

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        var previousKey = student.PhotoUrl;
        // Key is per-upload (new GUID) so a replaced photo never collides with a
        // cached copy of the old one; PhotoUrl stores the key, not a URL.
        var key = $"student-photos/{student.SchoolId}/{student.Id}/{Guid.CreateVersion7()}{ext}";
        await _storage.UploadAsync(new StorageUpload(key, content, contentType), ct);

        student.PhotoUrl = key;
        await _db.SaveChangesAsync(ct);

        // Best-effort cleanup of the previous file after the new key is durably
        // saved — a leak is preferable to a dangling reference.
        if (!string.IsNullOrEmpty(previousKey))
        {
            await _storage.DeleteAsync(previousKey, ct);
        }

        await _audit.LogAsync(
            entityType: nameof(Student),
            entityId: student.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "student.photo_updated",
            ct: ct);

        return StudentResponseDto.From(student);
    }

    public async Task<StudentResponseDto> RemovePhotoAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        var key = student.PhotoUrl;
        if (!string.IsNullOrEmpty(key))
        {
            student.PhotoUrl = null;
            await _db.SaveChangesAsync(ct);
            await _storage.DeleteAsync(key, ct);
        }

        return StudentResponseDto.From(student);
    }

    public async Task<StudentPhotoFile?> GetPhotoAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        // Scoped: a parent/student can only fetch a photo for a student in their
        // scope; anything else reads as not-found.
        var student = await _scope.Filter(_db.Students).FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        if (string.IsNullOrEmpty(student.PhotoUrl))
        {
            return null;
        }

        var stream = await _storage.OpenReadAsync(student.PhotoUrl, ct);
        return stream is null ? null : new StudentPhotoFile(stream, ContentTypeForKey(student.PhotoUrl));
    }

    private static string ContentTypeForKey(string key) => Path.GetExtension(key).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };

    public async Task<StudentResponseDto> SetUserAsync(Guid id, Guid? userId, CancellationToken ct = default)
    {
        EnsureTenant();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("student_not_found", "Student not found.");

        if (userId is { } uid)
        {
            await EnsureSchoolMemberAsync(uid, ct);
            var taken = await _db.Students.AnyAsync(s => s.UserId == uid && s.Id != id, ct);
            if (taken)
            {
                throw new ConflictException("That user is already linked to another student.");
            }
        }

        student.UserId = userId;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(Student),
            entityId: student.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: userId is null ? "student.user_unlinked" : "student.user_linked",
            ct: ct);

        return StudentResponseDto.From(student);
    }

    private async Task EnsureSchoolMemberAsync(Guid userId, CancellationToken ct)
    {
        // SchoolMemberships is tenant-filtered, so this checks membership of the
        // current school only.
        var isMember = await _db.SchoolMemberships.AnyAsync(m => m.UserId == userId, ct);
        if (!isMember)
        {
            throw new DomainException("user_not_member", "That user is not a member of this school.");
        }
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
