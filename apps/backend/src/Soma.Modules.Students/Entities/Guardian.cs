using Soma.Common.Abstractions;

namespace Soma.Modules.Students.Entities;

public class Guardian : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Phone { get; set; } = null!;
    public string? Email { get; set; }
    public string? Relationship { get; set; }

    // Optional link to the User account for this guardian (for the `parent`
    // role's children data scope: their students are those they guard).
    // Logical FK to identity Users; null until an account is linked.
    public Guid? UserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
