using Soma.Common.Abstractions;

namespace Soma.Modules.Fees.Entities;

public class FeeAssignment : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid StudentId { get; set; }
    public Guid FeeStructureId { get; set; }
    public decimal TotalKes { get; set; }
    public decimal PaidKes { get; set; }
    public decimal OutstandingKes => TotalKes - PaidKes;
    public FeeAssignmentStatus Status { get; set; }
    public DateOnly DueDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
