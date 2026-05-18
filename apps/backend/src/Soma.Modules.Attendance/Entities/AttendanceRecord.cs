using Soma.Common.Abstractions;

namespace Soma.Modules.Attendance.Entities;

// One row per (student, date). A whole-class register is composed of N of
// these rows; we don't model a Register/Session parent because attendance is
// the unit of audit and amendment.
public class AttendanceRecord : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid ClassId { get; set; }
    public Guid StudentId { get; set; }
    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
