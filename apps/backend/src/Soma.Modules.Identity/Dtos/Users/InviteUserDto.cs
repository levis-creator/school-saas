namespace Soma.Modules.Identity.Dtos.Users;

public sealed record InviteUserDto(
    string Email,
    string FirstName,
    string LastName,
    string RoleSlug);
