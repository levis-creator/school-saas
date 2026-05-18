namespace Soma.Modules.Identity.Entities;

// Per-user grant/deny over the role-derived permission set. Resolution at
// login:  effective = role_perms ∪ user_grants − user_denies.
public class PlatformUserPermissionOverride
{
    public Guid Id { get; set; }
    public Guid PlatformUserId { get; set; }
    public string PermissionCode { get; set; } = null!;

    // true  = grant (adds the permission even if the role doesn't have it)
    // false = deny  (removes the permission even if the role grants it)
    public bool IsGrant { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}
