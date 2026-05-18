using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.JsonWebTokens;
using Soma.Common.Auth;
using StackExchange.Redis;

namespace Soma.Api.Middleware;

// Per §6 of prompt.md: when permissions or features for a (user, school) change,
// the auth pipeline sets force_refresh:{userId}:{schoolId} in Redis. The next
// authenticated request is refused with 401 + X-Token-Refresh-Required so the
// frontend can transparently refresh and get a JWT with the new claims.
//
// Redis is optional — if no IConnectionMultiplexer is registered, the middleware
// is inert. The middleware authenticates the school scheme explicitly because
// UseAuthentication() does not pre-authenticate requests; schemes only run when
// AuthorizationMiddleware (or this middleware) calls AuthenticateAsync.
public sealed class ForceRefreshMiddleware
{
    private readonly RequestDelegate _next;

    public ForceRefreshMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, IServiceProvider services)
    {
        var redis = services.GetService<IConnectionMultiplexer>();
        if (redis is null)
        {
            await _next(context);
            return;
        }

        // Force-refresh only gates school-scheme requests. Platform JWTs have
        // no school_id and platform users re-login on token expiry anyway.
        // Skipping the school-scheme authenticate on /platform/* avoids the
        // signature-validation noise from running the school handler against
        // a platform-signed token on every admin request.
        if (context.Request.Path.StartsWithSegments("/platform"))
        {
            await _next(context);
            return;
        }

        var result = await context.AuthenticateAsync(SomaAuthSchemes.School);
        if (!result.Succeeded || result.Principal is null)
        {
            await _next(context);
            return;
        }

        var userId = result.Principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? result.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var schoolId = result.Principal.FindFirstValue(SomaJwtClaims.SchoolId);
        if (userId is null || schoolId is null)
        {
            await _next(context);
            return;
        }

        var db = redis.GetDatabase();
        var key = $"force_refresh:{userId}:{schoolId}";
        if (await db.KeyExistsAsync(key))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers["X-Token-Refresh-Required"] = "true";
            await context.Response.WriteAsJsonAsync(new { error = "token_refresh_required" });
            return;
        }

        await _next(context);
    }
}
