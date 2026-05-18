using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Dtos.PlatformUsers;

public sealed record PlatformUserListItemDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string RoleSlug,
    UserStatus Status,
    DateTimeOffset CreatedAt);
