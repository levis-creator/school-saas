using Soma.Common.Abstractions;

namespace Soma.Modules.Fees.Entities;

public class FeeStructure : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string Name { get; set; } = null!;
    public string AcademicYear { get; set; } = null!;
    public decimal TotalKes { get; set; }
    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
