namespace Soma.Infrastructure.Auth.RefreshTokens;

public sealed record RefreshTokenValidation(
    Guid TokenId,
    Guid UserId,
    Guid SchoolId,
    DateTimeOffset ExpiresAt);
