namespace Soma.Modules.Identity.Dtos.Users;

public sealed record InviteUserResponseDto(
    Guid InvitationId,
    string Email,
    DateTimeOffset ExpiresAt,
    string AcceptUrl);
