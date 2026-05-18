namespace Soma.Modules.Identity.Dtos.Auth;

public sealed record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    string RoleSlug,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Features);
