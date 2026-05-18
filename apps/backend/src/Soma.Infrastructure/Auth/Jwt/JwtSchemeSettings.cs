namespace Soma.Infrastructure.Auth.Jwt;

public sealed class JwtSchemeSettings
{
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public string Key { get; init; } = "";
    public int AccessLifetimeMinutes { get; init; } = 15;
    public int RefreshLifetimeDays { get; init; } = 7;
}
