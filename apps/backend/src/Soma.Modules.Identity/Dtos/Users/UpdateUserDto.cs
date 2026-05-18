namespace Soma.Modules.Identity.Dtos.Users;

public sealed record UpdateUserDto(
    string FirstName,
    string LastName,
    string? Phone);
