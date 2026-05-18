namespace Soma.Modules.Timetable.Dtos;

public sealed record UpsertTimetableSlotDto(
    Guid ClassId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string Subject,
    Guid? TeacherUserId,
    string? Room);
