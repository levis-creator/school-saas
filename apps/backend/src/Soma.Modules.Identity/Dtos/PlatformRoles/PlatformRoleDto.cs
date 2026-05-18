namespace Soma.Modules.Identity.Dtos.PlatformRoles;

public sealed record PlatformRoleDto(
    Guid Id,
    string Slug,
    string Name,
    string? Description,
    bool IsSystem,
    IReadOnlyList<string> Permissions);
