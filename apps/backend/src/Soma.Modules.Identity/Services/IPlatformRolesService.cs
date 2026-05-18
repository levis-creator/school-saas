using Soma.Modules.Identity.Dtos.PlatformRoles;

namespace Soma.Modules.Identity.Services;

public interface IPlatformRolesService
{
    Task<IReadOnlyList<PlatformRoleDto>> ListAsync(CancellationToken ct = default);

    Task<PlatformRoleDto> CreateRoleAsync(
        CreatePlatformRoleDto request,
        CancellationToken ct = default);

    Task<PlatformRoleDto> UpdateRoleAsync(
        Guid roleId,
        UpdatePlatformRoleDto request,
        CancellationToken ct = default);

    Task DeleteRoleAsync(
        Guid roleId,
        CancellationToken ct = default);

    Task<PlatformRoleDto> UpdateRolePermissionsAsync(
        Guid roleId,
        UpdateRolePermissionsDto request,
        CancellationToken ct = default);

    Task<PlatformUserPermissionsDto> GetUserPermissionsAsync(
        Guid platformUserId,
        CancellationToken ct = default);

    Task<PlatformUserPermissionsDto> UpdateUserOverridesAsync(
        Guid platformUserId,
        UpdateUserPermissionOverridesDto request,
        Guid actingUserId,
        CancellationToken ct = default);

    // Used by the JWT issuer to embed the effective permission set at login.
    Task<IReadOnlyList<string>> ResolveEffectivePermissionsAsync(
        Guid platformUserId,
        string roleSlug,
        CancellationToken ct = default);
}
