using Microsoft.AspNetCore.Authorization;

namespace Soma.Infrastructure.Auth.Authorization;

// Separate type from PermissionRequirement so that a school-side
// `Permission:<code>` policy can never accidentally succeed against a
// platform JWT (or vice versa). The handler enforces the scheme split.
public sealed class PlatformPermissionRequirement : IAuthorizationRequirement
{
    public PlatformPermissionRequirement(string permission)
    {
        Permission = permission;
    }

    public string Permission { get; }
}
