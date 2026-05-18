using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Dtos.Users;

public sealed record UserResponseDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? Phone,
    UserStatus Status,
    DateTimeOffset? EmailVerifiedAt,
    string RoleSlug,
    Guid RoleId,
    Guid MembershipId,
    SchoolMembershipStatus MembershipStatus);
