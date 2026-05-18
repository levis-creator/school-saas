using Soma.Common.Permissions;

namespace Soma.Modules.Audit.Permissions;

// Re-exports for module callers — the canonical const is in SomaPermissions.
public static class AuditPermissions
{
    public const string Read = SomaPermissions.AuditRead;
}
