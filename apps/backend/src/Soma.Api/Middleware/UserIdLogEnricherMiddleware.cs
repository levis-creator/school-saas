using System.Security.Claims;
using Serilog.Context;
using Soma.Common.Auth;

namespace Soma.Api.Middleware;

// Pushes user_id onto Serilog's LogContext for the rest of the request so any
// log written by services / controllers includes the authenticated user even
// when the per-request EnrichDiagnosticContext line is the only summary entry.
// Runs after UseAuthentication, before UseAuthorization.
public sealed class UserIdLogEnricherMiddleware
{
    private readonly RequestDelegate _next;

    public UserIdLogEnricherMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        var userId = context.User.FindFirstValue(SomaJwtClaims.Sub)
                     ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            await _next(context);
            return;
        }

        using (LogContext.PushProperty("user_id", userId))
        {
            await _next(context);
        }
    }
}
