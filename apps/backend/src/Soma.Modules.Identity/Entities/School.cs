using Soma.Common.Abstractions;

namespace Soma.Modules.Identity.Entities;

public class School : IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public string Subdomain { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? PrimaryColor { get; set; }
    public string? LogoUrl { get; set; }
    public SchoolStatus Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
