namespace Soma.Modules.Identity.Dtos.PlatformRoles;

// Bundles roles with the canonical permission list so the UI gets both in
// one roundtrip and has a single source of truth for what permissions exist.
public sealed record PlatformRolesListResponse(
    IReadOnlyList<PlatformRoleDto> Roles,
    IReadOnlyList<string> AllPermissions);
