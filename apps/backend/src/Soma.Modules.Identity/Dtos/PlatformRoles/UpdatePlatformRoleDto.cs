namespace Soma.Modules.Identity.Dtos.PlatformRoles;

// Only metadata (name, description) is mutable post-creation. Slug stays
// locked because it's referenced in audit rows and JWT-resolution code.
// Permissions are managed by the separate /permissions sub-resource.
public sealed record UpdatePlatformRoleDto(
    string Name,
    string? Description);
