using Soma.Common.Permissions;

namespace Soma.Modules.Billing.Permissions;

public static class BillingPermissions
{
    public const string Read   = SomaPermissions.SettingsWrite;
    public const string Manage = SomaPermissions.SettingsWrite;
}
