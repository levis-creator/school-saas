using Microsoft.AspNetCore.Authorization;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth.Authorization;

public sealed class AnyPermissionHandler : AuthorizationHandler<AnyPermissionRequirement>
{
    // Mirrors PermissionHandler's bypasses: school_owner has every school
    // permission; platform super_admin bypasses platform checks.
    private const string SchoolOwnerSlug = "school_owner";
    private const string PlatformSuperAdminSlug = "super_admin";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AnyPermissionRequirement requirement)
    {
        var roleSlug = context.User.FindFirst(SomaJwtClaims.RoleSlug)?.Value;
        var isPlatform = context.User.HasClaim(SomaJwtClaims.PlatformUser, "true");

        if (roleSlug == SchoolOwnerSlug
            || (isPlatform && roleSlug == PlatformSuperAdminSlug)
            || requirement.Permissions.Any(p => context.User.HasClaim(SomaJwtClaims.Permission, p)))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
