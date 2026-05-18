using Soma.Modules.Timetable.Entities;

namespace Soma.Modules.Timetable.Dtos;

public sealed record TimetableSlotDto(
    Guid Id,
    Guid ClassId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string Subject,
    Guid? TeacherUserId,
    string? Room)
{
    public static TimetableSlotDto From(TimetableSlot s) => new(
        s.Id, s.ClassId, s.DayOfWeek, s.StartTime, s.EndTime,
        s.Subject, s.TeacherUserId, s.Room);
}
