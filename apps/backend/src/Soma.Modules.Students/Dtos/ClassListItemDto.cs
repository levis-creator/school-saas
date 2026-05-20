using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

// Lightweight class projection for pickers/filters (the students list class
// filter, and later the attendance/timetable class selectors). Read-only —
// class CRUD is not exposed here.
public sealed record ClassListItemDto(
    Guid Id,
    string Name,
    string Level,
    string AcademicYear)
{
    public static ClassListItemDto From(Class c) => new(c.Id, c.Name, c.Level, c.AcademicYear);
}
