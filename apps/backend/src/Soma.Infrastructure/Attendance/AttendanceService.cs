using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Attendance.Dtos;
using Soma.Modules.Attendance.Entities;
using Soma.Modules.Attendance.Services;

namespace Soma.Infrastructure.Attendance;

public sealed class AttendanceService : IAttendanceService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;

    public AttendanceService(SomaDbContext db, ICurrentSchool currentSchool)
    {
        _db = db;
        _currentSchool = currentSchool;
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> MarkAsync(MarkAttendanceDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;
        var classExists = await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct);
        if (!classExists)
        {
            throw new NotFoundException("class_not_found", "Class not found in this school.");
        }

        // Upsert per (student, date): the unique index lets us treat this as
        // idempotent — teachers can amend a register without 409s.
        var studentIds = request.Entries.Select(e => e.StudentId).ToList();
        var existing = await _db.AttendanceRecords
            .Where(r => r.Date == request.Date && studentIds.Contains(r.StudentId))
            .ToDictionaryAsync(r => r.StudentId, ct);

        var saved = new List<AttendanceRecord>();
        foreach (var entry in request.Entries)
        {
            if (existing.TryGetValue(entry.StudentId, out var record))
            {
                record.Status = entry.Status;
                record.Note = entry.Note;
                record.ClassId = request.ClassId;
            }
            else
            {
                record = new AttendanceRecord
                {
                    Id = Guid.CreateVersion7(),
                    SchoolId = schoolId,
                    ClassId = request.ClassId,
                    StudentId = entry.StudentId,
                    Date = request.Date,
                    Status = entry.Status,
                    Note = entry.Note,
                };
                _db.AttendanceRecords.Add(record);
            }
            saved.Add(record);
        }
        await _db.SaveChangesAsync(ct);
        return saved.Select(AttendanceRecordDto.From).ToList();
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> ListForClassDayAsync(Guid classId, DateOnly date, CancellationToken ct = default)
    {
        EnsureTenant();
        var rows = await _db.AttendanceRecords
            .Where(r => r.ClassId == classId && r.Date == date)
            .OrderBy(r => r.StudentId)
            .ToListAsync(ct);
        return rows.Select(AttendanceRecordDto.From).ToList();
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> ListForStudentRangeAsync(Guid studentId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        EnsureTenant();
        if (to < from)
        {
            throw new DomainException("invalid_range", "'to' must be on or after 'from'.");
        }
        var rows = await _db.AttendanceRecords
            .Where(r => r.StudentId == studentId && r.Date >= from && r.Date <= to)
            .OrderBy(r => r.Date)
            .ToListAsync(ct);
        return rows.Select(AttendanceRecordDto.From).ToList();
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
