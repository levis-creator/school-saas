using Soma.Modules.Attendance.Entities;

namespace Soma.Modules.Attendance.Dtos;

public sealed record AttendanceRecordDto(
    Guid Id,
    Guid StudentId,
    Guid ClassId,
    DateOnly Date,
    AttendanceStatus Status,
    string? Note)
{
    public static AttendanceRecordDto From(AttendanceRecord r) => new(
        r.Id, r.StudentId, r.ClassId, r.Date, r.Status, r.Note);
}
