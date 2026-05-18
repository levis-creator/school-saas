using Soma.Modules.Attendance.Entities;

namespace Soma.Modules.Attendance.Dtos;

public sealed record MarkAttendanceDto(
    Guid ClassId,
    DateOnly Date,
    IReadOnlyList<MarkAttendanceEntryDto> Entries);

public sealed record MarkAttendanceEntryDto(
    Guid StudentId,
    AttendanceStatus Status,
    string? Note);
