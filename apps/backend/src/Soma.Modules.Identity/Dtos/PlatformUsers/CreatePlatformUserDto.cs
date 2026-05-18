namespace Soma.Modules.Identity.Dtos.PlatformUsers;

public sealed record CreatePlatformUserDto(
    string Email,
    string FirstName,
    string LastName,
    string RoleSlug,
    string Password);
