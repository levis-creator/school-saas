using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Soma.Common.Auth;
using Soma.Common.Tenancy;

namespace Soma.Infrastructure.Auth.Authorization;

public sealed class SubdomainMatchHandler : AuthorizationHandler<SubdomainMatchRequirement>
{
    private readonly IHttpContextAccessor _http;

    public SubdomainMatchHandler(IHttpContextAccessor http)
    {
        _http = http;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SubdomainMatchRequirement requirement)
    {
        // Platform JWTs do not carry a school_id — the platform scheme is exempt
        // (a platform-only endpoint must use [Authorize(AuthenticationSchemes = "PlatformScheme")]).
        if (context.User.HasClaim(c => c.Type == SomaJwtClaims.PlatformUser))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var resolved = _http.HttpContext?.Items["CurrentSchool"] as ResolvedSchool;
        var jwtSchool = context.User.FindFirst(SomaJwtClaims.SchoolId)?.Value;

        if (resolved is not null
            && jwtSchool is not null
            && string.Equals(jwtSchool, resolved.Id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
