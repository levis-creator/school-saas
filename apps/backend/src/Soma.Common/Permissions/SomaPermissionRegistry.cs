using Soma.Common.Reflection;

namespace Soma.Common.Permissions;

public static class SomaPermissionRegistry
{
    public static IReadOnlyList<string> All { get; } = ConstantStringRegistry.From(typeof(SomaPermissions));
}
