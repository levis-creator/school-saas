using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Soma.Common.Abstractions;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth.Jwt;

public sealed class JwtIssuer : IJwtIssuer
{
    private readonly JwtSettings _settings;
    private readonly IClock _clock;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtIssuer(IOptions<JwtSettings> settings, IClock clock)
    {
        _settings = settings.Value;
        _clock = clock;
    }

    public JwtIssued IssueSchoolToken(
        Guid userId,
        Guid schoolId,
        Guid roleId,
        string roleSlug,
        Guid membershipId,
        IReadOnlyList<string> permissions,
        IReadOnlyList<string> features,
        string? scope)
    {
        var claims = BuildBaseClaims(userId, roleId, roleSlug);
        claims.Add(new Claim(SomaJwtClaims.SchoolId, schoolId.ToString()));
        claims.Add(new Claim(SomaJwtClaims.MembershipId, membershipId.ToString()));

        AddMultiClaim(claims, SomaJwtClaims.Permission, permissions);
        AddMultiClaim(claims, SomaJwtClaims.Feature, features);

        if (!string.IsNullOrEmpty(scope))
        {
            claims.Add(new Claim(SomaJwtClaims.Scope, scope));
        }

        return Issue(_settings.School, claims);
    }

    public JwtIssued IssuePlatformToken(
        Guid userId,
        Guid roleId,
        string roleSlug,
        IReadOnlyList<string> permissions)
    {
        var claims = BuildBaseClaims(userId, roleId, roleSlug);
        claims.Add(new Claim(SomaJwtClaims.PlatformUser, "true"));
        AddMultiClaim(claims, SomaJwtClaims.Permission, permissions);

        return Issue(_settings.Platform, claims);
    }

    public JwtIssued IssueImpersonationToken(
        Guid impersonatedUserId,
        Guid schoolId,
        Guid roleId,
        string roleSlug,
        Guid membershipId,
        IReadOnlyList<string> permissions,
        IReadOnlyList<string> features,
        Guid platformUserId)
    {
        // Signed by the SCHOOL key so it validates against SchoolScheme just
        // like a normal session token. The impersonated_by claim is the only
        // way a school-side handler can tell this is a platform-initiated
        // session and render the banner / route audit accordingly.
        var claims = BuildBaseClaims(impersonatedUserId, roleId, roleSlug);
        claims.Add(new Claim(SomaJwtClaims.SchoolId, schoolId.ToString()));
        claims.Add(new Claim(SomaJwtClaims.MembershipId, membershipId.ToString()));
        claims.Add(new Claim(SomaJwtClaims.ImpersonatedBy, platformUserId.ToString()));
        AddMultiClaim(claims, SomaJwtClaims.Permission, permissions);
        AddMultiClaim(claims, SomaJwtClaims.Feature, features);

        return Issue(_settings.School, claims);
    }

    private static List<Claim> BuildBaseClaims(Guid userId, Guid roleId, string roleSlug) =>
    [
        new(JwtRegisteredClaimNames.Sub, userId.ToString()),
        new(SomaJwtClaims.RoleId, roleId.ToString()),
        new(SomaJwtClaims.RoleSlug, roleSlug),
        new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
    ];

    private static void AddMultiClaim(List<Claim> claims, string type, IReadOnlyList<string> values)
    {
        foreach (var v in values)
        {
            claims.Add(new Claim(type, v));
        }
    }

    private JwtIssued Issue(JwtSchemeSettings scheme, IList<Claim> claims)
    {
        var now = _clock.UtcNow.UtcDateTime;
        var expires = now.AddMinutes(scheme.AccessLifetimeMinutes);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(scheme.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = scheme.Issuer,
            Audience = scheme.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = credentials,
            Subject = new ClaimsIdentity(claims),
        };

        var token = _handler.CreateToken(descriptor);
        return new JwtIssued(token, new DateTimeOffset(expires, TimeSpan.Zero));
    }
}
