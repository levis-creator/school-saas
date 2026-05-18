namespace Soma.Infrastructure.Auth.Permissions;

public sealed record ResolvedPermissions(
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Features,
    string? Scope);
