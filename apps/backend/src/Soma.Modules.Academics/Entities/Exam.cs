using Soma.Common.Abstractions;

namespace Soma.Modules.Academics.Entities;

public class Exam : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid ClassId { get; set; }
    public string Name { get; set; } = null!;
    public string AcademicYear { get; set; } = null!;
    public string Term { get; set; } = null!;
    public DateOnly ExamDate { get; set; }
    public GradingSystem GradingSystem { get; set; }
    public ExamStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
