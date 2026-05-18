using Soma.Common.Abstractions;

namespace Soma.Modules.Identity.Entities;

public class UserPermissionOverride : ITenantScoped, IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid UserId { get; set; }
    public Guid PermissionId { get; set; }
    public bool Granted { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
