using Microsoft.AspNetCore.Authorization;

namespace Soma.Infrastructure.Auth.Authorization;

// Gate that succeeds when the user holds ANY of the listed permissions — used
// where one endpoint is reachable by several scoped permissions (e.g. the
// student read-path: students.read OR students.read.own OR students.read.children).
// The narrowing of the *data* by which permission was matched happens in the
// service layer (IStudentDataScope), not here.
public sealed class AnyPermissionRequirement : IAuthorizationRequirement
{
    public AnyPermissionRequirement(IReadOnlyList<string> permissions)
    {
        Permissions = permissions;
    }

    public IReadOnlyList<string> Permissions { get; }
}
