using Microsoft.AspNetCore.Authorization;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth.Authorization;

// Authorizes platform endpoints. Three things must all hold:
//   1. The token was issued under the Platform scheme (platform_user=true).
//   2. The role is super_admin (bypass), OR the resolved permission set
//      embedded in the JWT contains the required code.
//
// Scheme isolation is deliberate: even if a school-side JWT somehow ended up
// with a permission claim shaped like "platform.schools.read", it would NOT
// satisfy this requirement because it lacks the platform_user marker.
public sealed class PlatformPermissionHandler : AuthorizationHandler<PlatformPermissionRequirement>
{
    private const string SuperAdminSlug = "super_admin";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PlatformPermissionRequirement requirement)
    {
        var isPlatform = context.User.HasClaim(SomaJwtClaims.PlatformUser, "true");
        if (!isPlatform)
        {
            return Task.CompletedTask;
        }

        var roleSlug = context.User.FindFirst(SomaJwtClaims.RoleSlug)?.Value;
        if (roleSlug == SuperAdminSlug
            || context.User.HasClaim(SomaJwtClaims.Permission, requirement.Permission))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
