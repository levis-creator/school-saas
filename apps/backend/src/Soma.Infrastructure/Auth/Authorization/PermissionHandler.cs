using Microsoft.AspNetCore.Authorization;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth.Authorization;

public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    // school_owner bypasses individual permission checks (§6 of prompt.md);
    // platform super_admin bypasses platform permission checks.
    private const string SchoolOwnerSlug = "school_owner";
    private const string PlatformSuperAdminSlug = "super_admin";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var roleSlug = context.User.FindFirst(SomaJwtClaims.RoleSlug)?.Value;
        var isPlatform = context.User.HasClaim(SomaJwtClaims.PlatformUser, "true");

        if (roleSlug == SchoolOwnerSlug
            || (isPlatform && roleSlug == PlatformSuperAdminSlug)
            || context.User.HasClaim(SomaJwtClaims.Permission, requirement.Permission))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
