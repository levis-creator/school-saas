using Soma.Common.Reflection;

namespace Soma.Common.Permissions;

public static class PlatformPermissionRegistry
{
    public static IReadOnlyList<string> All { get; } = ConstantStringRegistry.From(typeof(PlatformPermissions));

    // Display grouping used by the management UI. Keep stable — the admin
    // console renders permission checkboxes in this exact order.
    public sealed record Group(string Label, IReadOnlyList<string> Codes);

    public static IReadOnlyList<Group> Groups { get; } = new List<Group>
    {
        new("Schools", new[] { PlatformPermissions.SchoolsRead, PlatformPermissions.SchoolsWrite }),
        new("Subscriptions", new[] { PlatformPermissions.SubscriptionsRead, PlatformPermissions.SubscriptionsWrite }),
        new("Subscription tiers", new[] { PlatformPermissions.TiersRead, PlatformPermissions.TiersWrite }),
        new("Invoices", new[] { PlatformPermissions.InvoicesRead, PlatformPermissions.InvoicesWrite }),
        new("Operators", new[] { PlatformPermissions.UsersRead, PlatformPermissions.UsersWrite }),
        new("Audit log", new[] { PlatformPermissions.AuditRead, PlatformPermissions.AuditExport }),
        new("Roles & permissions", new[]
        {
            PlatformPermissions.RolesRead,
            PlatformPermissions.RolesWrite,
            PlatformPermissions.PermissionsAssign
        }),
        new("Content", new[]
        {
            PlatformPermissions.ContentRead,
            PlatformPermissions.ContentWrite
        }),
        new("Feature overrides", new[]
        {
            PlatformPermissions.FeaturesRead,
            PlatformPermissions.FeaturesWrite
        }),
        new("Other", new[]
        {
            PlatformPermissions.StatsRead,
            PlatformPermissions.Impersonate
        })
    };
}
