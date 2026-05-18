using Soma.Common.Abstractions;

namespace Soma.Modules.Identity.Entities;

public class Invitation : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string Email { get; set; } = null!;
    public Guid RoleId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTimeOffset ExpiresAt { get; set; }
    public InvitationStatus Status { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public Guid? AcceptedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
