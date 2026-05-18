using Soma.Common.Permissions;

namespace Soma.Modules.Identity.Permissions;

// Re-exports for module callers — canonical const lives in SomaPermissions.
public static class IdentityPermissions
{
    public const string Read   = SomaPermissions.UsersRead;
    public const string Invite = SomaPermissions.UsersInvite;
    public const string Write  = SomaPermissions.UsersWrite;
    public const string Delete = SomaPermissions.UsersDelete;
}
