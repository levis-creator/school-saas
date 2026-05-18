using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Timetable.Dtos;
using Soma.Modules.Timetable.Entities;
using Soma.Modules.Timetable.Services;

namespace Soma.Infrastructure.Timetable;

public sealed class TimetableService : ITimetableService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;

    public TimetableService(SomaDbContext db, ICurrentSchool currentSchool)
    {
        _db = db;
        _currentSchool = currentSchool;
    }

    public async Task<TimetableSlotDto> CreateAsync(UpsertTimetableSlotDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        if (request.EndTime <= request.StartTime)
        {
            throw new DomainException("invalid_slot", "End time must be after start time.");
        }

        var classExists = await _db.Classes.AnyAsync(c => c.Id == request.ClassId, ct);
        if (!classExists)
        {
            throw new NotFoundException("class_not_found", "Class not found in this school.");
        }

        // Overlap guard for the same class + day. Two slots that touch at the
        // edge (one ends exactly when the next starts) are not an overlap.
        var clashes = await _db.TimetableSlots
            .AnyAsync(s => s.ClassId == request.ClassId
                            && s.DayOfWeek == request.DayOfWeek
                            && s.StartTime < request.EndTime
                            && request.StartTime < s.EndTime, ct);
        if (clashes)
        {
            throw new ConflictException("Another slot occupies that time on the same day.");
        }

        var slot = new TimetableSlot
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _currentSchool.Id,
            ClassId = request.ClassId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Subject = request.Subject,
            TeacherUserId = request.TeacherUserId,
            Room = request.Room,
        };
        _db.TimetableSlots.Add(slot);
        await _db.SaveChangesAsync(ct);
        return TimetableSlotDto.From(slot);
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> ListForClassAsync(Guid classId, CancellationToken ct = default)
    {
        EnsureTenant();
        var rows = await _db.TimetableSlots
            .Where(s => s.ClassId == classId)
            .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime)
            .ToListAsync(ct);
        return rows.Select(TimetableSlotDto.From).ToList();
    }

    public async Task<IReadOnlyList<TimetableSlotDto>> ListForTeacherAsync(Guid teacherUserId, CancellationToken ct = default)
    {
        EnsureTenant();
        var rows = await _db.TimetableSlots
            .Where(s => s.TeacherUserId == teacherUserId)
            .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime)
            .ToListAsync(ct);
        return rows.Select(TimetableSlotDto.From).ToList();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var slot = await _db.TimetableSlots.FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("slot_not_found", "Timetable slot not found.");
        _db.TimetableSlots.Remove(slot);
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
