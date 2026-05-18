using Hangfire;
using Hangfire.Dashboard;
using Soma.Common.Auth;

namespace Soma.Api.Extensions;

public static class HangfireDashboardSetup
{
    // Mounts the Hangfire dashboard at /hangfire, gated to platform super_admins.
    // Skips mounting when Hangfire was not registered (e.g. tests without DB).
    public static IApplicationBuilder UseSomaHangfireDashboard(this WebApplication app)
    {
        if (app.Services.GetService(typeof(JobStorage)) is null)
        {
            return app;
        }

        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = [new PlatformSuperAdminAuthorizationFilter()],
            DashboardTitle = "Soma — Background Jobs",
        });
        return app;
    }

    private sealed class PlatformSuperAdminAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var httpContext = context.GetHttpContext();
            var user = httpContext.User;
            if (user.Identity?.IsAuthenticated != true)
            {
                return false;
            }

            var isPlatform = user.HasClaim(SomaJwtClaims.PlatformUser, "true");
            var roleSlug = user.FindFirst(SomaJwtClaims.RoleSlug)?.Value;
            return isPlatform && roleSlug == "super_admin";
        }
    }
}
