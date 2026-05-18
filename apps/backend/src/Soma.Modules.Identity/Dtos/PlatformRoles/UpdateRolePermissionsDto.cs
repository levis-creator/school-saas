namespace Soma.Modules.Identity.Dtos.PlatformRoles;

// Idempotent replace — caller sends the full desired set, server diffs it
// against the current set and adds/removes accordingly.
public sealed record UpdateRolePermissionsDto(IReadOnlyList<string> Permissions);
