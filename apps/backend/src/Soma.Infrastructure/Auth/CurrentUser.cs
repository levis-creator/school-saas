using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Soma.Common.Abstractions;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public CurrentUser(IHttpContextAccessor http)
    {
        _http = http;
    }

    private ClaimsPrincipal? Principal => _http.HttpContext?.User;

    public Guid Id
    {
        get
        {
            var sub = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(sub, out var g) ? g : Guid.Empty;
        }
    }

    public string? Email => Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public string? RoleSlug => Principal?.FindFirstValue(SomaJwtClaims.RoleSlug);

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public IReadOnlyList<string> Permissions =>
        Principal?.FindAll(SomaJwtClaims.Permission).Select(c => c.Value).ToArray()
        ?? Array.Empty<string>();

    public IReadOnlyList<string> Features =>
        Principal?.FindAll(SomaJwtClaims.Feature).Select(c => c.Value).ToArray()
        ?? Array.Empty<string>();
}
