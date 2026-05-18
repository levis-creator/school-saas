namespace Soma.Modules.Identity.Entities;

// Many-to-many between PlatformRole and a permission code from
// Soma.Common.Permissions.PlatformPermissions. We store the *code* directly
// (not a foreign key to a permissions table) because the canonical list lives
// in code (PlatformPermissionRegistry) — DB migration drives the schema, not
// a permissions catalog.
public class PlatformRolePermission
{
    public Guid RoleId { get; set; }
    public string PermissionCode { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
}
