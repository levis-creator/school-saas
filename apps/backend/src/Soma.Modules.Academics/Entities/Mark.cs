using Soma.Common.Abstractions;

namespace Soma.Modules.Academics.Entities;

public class Mark : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid ExamId { get; set; }
    public Guid StudentId { get; set; }
    public string Subject { get; set; } = null!;
    public decimal Score { get; set; }
    public decimal MaxScore { get; set; }
    public string? Grade { get; set; }
    public int? Position { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
