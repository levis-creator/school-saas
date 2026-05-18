using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Dtos.Users;

public sealed record UserListItemDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    UserStatus Status,
    string RoleSlug,
    SchoolMembershipStatus MembershipStatus);
