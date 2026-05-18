namespace Soma.Infrastructure.Auth.Jwt;

public sealed record JwtIssued(string Token, DateTimeOffset ExpiresAt);
