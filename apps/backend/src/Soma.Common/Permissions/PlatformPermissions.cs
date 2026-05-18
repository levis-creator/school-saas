namespace Soma.Common.Permissions;

// Platform-side permission codes (admin.soma.co.ke). Lives in Soma.Common so
// both the auth pipeline and the platform UI feature can reference these by
// constant rather than by stringly-typed magic value.
//
// Enforcement on existing platform controllers is a follow-up — for now these
// codes are surfaced for *management* (role permissions + per-user overrides)
// and embedded in the platform JWT, but the controllers still gate on the
// hardcoded `super_admin` role check.
public static class PlatformPermissions
{
    // Schools
    public const string SchoolsRead  = "platform.schools.read";
    public const string SchoolsWrite = "platform.schools.write";

    // School subscriptions (platform-side tier assignment + lifecycle).
    // Separate from `platform.schools.*` so an operator can be allowed to read
    // schools but not move them between tiers.
    public const string SubscriptionsRead  = "platform.subscriptions.read";
    public const string SubscriptionsWrite = "platform.subscriptions.write";

    // Subscription tier *catalog* — managing the menu of tiers (Starter/Growth/Pro
    // and any custom plans). Split from `platform.subscriptions.*` so a pricing
    // owner can edit the catalog without also being able to mutate per-school
    // assignments, and vice versa.
    public const string TiersRead  = "platform.tiers.read";
    public const string TiersWrite = "platform.tiers.write";

    // Invoices — billing inspection and write actions (mark-paid, void).
    // Split from `platform.subscriptions.*` so support agents can READ invoices
    // for triage without holding subscription-write privileges, and so that
    // mark-paid/void can be revoked separately from tier-change rights.
    public const string InvoicesRead  = "platform.invoices.read";
    public const string InvoicesWrite = "platform.invoices.write";

    // Stats / dashboard
    public const string StatsRead = "platform.stats.read";

    // Platform operators
    public const string UsersRead  = "platform.users.read";
    public const string UsersWrite = "platform.users.write";

    // Audit log
    public const string AuditRead   = "platform.audit.read";
    public const string AuditExport = "platform.audit.export";

    // Impersonation
    public const string Impersonate = "platform.impersonate";

    // Roles & permissions assignment
    public const string RolesRead          = "platform.roles.read";
    public const string RolesWrite         = "platform.roles.write";
    public const string PermissionsAssign  = "platform.permissions.assign";

    // Content management (system announcements / customer-facing content).
    // Primary surface for the `content_manager` platform role.
    public const string ContentRead  = "platform.content.read";
    public const string ContentWrite = "platform.content.write";

    // Global feature overrides (kill switch / force-on). Held by platform
    // operators who manage feature rollout, not by content managers.
    public const string FeaturesRead  = "platform.features.read";
    public const string FeaturesWrite = "platform.features.write";
}
