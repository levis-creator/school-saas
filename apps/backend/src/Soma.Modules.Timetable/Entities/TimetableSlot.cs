using Soma.Common.Abstractions;

namespace Soma.Modules.Timetable.Entities;

public class TimetableSlot : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid ClassId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Subject { get; set; } = null!;
    public Guid? TeacherUserId { get; set; }
    public string? Room { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
