using Soma.Common.Abstractions;

namespace Soma.Modules.Identity.Entities;

public class Role : IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }

    public Guid? SchoolId { get; set; }

    public string Slug { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
