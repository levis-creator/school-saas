namespace Soma.Modules.Identity.Dtos.PlatformRoles;

// Slug is auto-derived from Name (snake_case) to keep the UX simple and
// guarantee a slug exists. Initial permissions are optional — operators can
// leave them empty and fill in via the role permissions editor.
public sealed record CreatePlatformRoleDto(
    string Name,
    string? Description,
    IReadOnlyList<string>? Permissions);
