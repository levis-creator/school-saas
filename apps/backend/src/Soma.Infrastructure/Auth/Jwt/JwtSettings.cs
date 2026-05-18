namespace Soma.Infrastructure.Auth.Jwt;

public sealed class JwtSettings
{
    public JwtSchemeSettings School { get; init; } = new();
    public JwtSchemeSettings Platform { get; init; } = new();
}
