namespace Soma.Modules.Identity.Dtos.PlatformRoles;

public sealed record PlatformUserPermissionOverrideDto(
    string PermissionCode,
    bool IsGrant);

public sealed record PlatformUserPermissionsDto(
    Guid UserId,
    string RoleSlug,
    IReadOnlyList<string> RolePermissions,
    IReadOnlyList<PlatformUserPermissionOverrideDto> Overrides,
    IReadOnlyList<string> EffectivePermissions);

// Idempotent replace of the user's overrides. Each entry is either a grant
// (adds a perm the role doesn't have) or a deny (removes a perm the role does
// have). Server validates that no override duplicates a code.
public sealed record UpdateUserPermissionOverridesDto(
    IReadOnlyList<PlatformUserPermissionOverrideDto> Overrides);
