using Soma.Common.Permissions;

namespace Soma.Infrastructure.Persistence.Seeders;

internal static class SystemRoleDefinitions
{
    public sealed record SystemRole(string Slug, string Name, string Description, IReadOnlyList<string> Permissions);

    private static readonly string[] AllPermissions = SomaPermissionRegistry.All.ToArray();

    public static readonly IReadOnlyList<SystemRole> Roles =
    [
        new("school_owner", "School Owner", "Founder/director — full access", AllPermissions),

        new("principal", "Principal", "Head of school", AllPermissions
            .Where(p => p != SomaPermissions.SettingsWrite).Append(SomaPermissions.SettingsWrite).ToArray()),

        new("deputy_principal", "Deputy Principal", "Second in command", AllPermissions
            .Where(p => !p.StartsWith("fees.mpesa")).ToArray()),

        new("head_of_department", "Head of Department", "Department lead",
        [
            SomaPermissions.UsersRead,
            SomaPermissions.StudentsRead,
            SomaPermissions.MarksWrite,
            SomaPermissions.ReportCardsGenerate,
            SomaPermissions.AttendanceWrite,
            SomaPermissions.AnalyticsRead,
        ]),

        new("class_teacher", "Class Teacher", "Owns a class",
        [
            SomaPermissions.StudentsRead,
            SomaPermissions.AttendanceWrite,
            SomaPermissions.MarksWrite,
            SomaPermissions.ReportCardsGenerate,
        ]),

        new("subject_teacher", "Subject Teacher", "Teaches a subject",
        [
            SomaPermissions.StudentsRead,
            SomaPermissions.MarksWrite,
        ]),

        new("bursar", "Bursar", "Finance — fees, statements, M-Pesa",
        [
            SomaPermissions.StudentsRead,
            SomaPermissions.FeesRead,
            SomaPermissions.FeesWrite,
            SomaPermissions.MpesaInitiate,
            SomaPermissions.UsersRead,
        ]),

        new("receptionist", "Receptionist", "Front desk",
        [
            SomaPermissions.StudentsRead,
            SomaPermissions.UsersRead,
        ]),

        new("parent", "Parent", "Sees only their children",
        [
            SomaPermissions.StudentsReadChildren,
            SomaPermissions.FeesRead,
        ]),

        new("student", "Student", "Sees only own record",
        [
            SomaPermissions.StudentsReadOwn,
        ]),
    ];

    public sealed record PlatformRoleDef(
        string Slug,
        string Name,
        string Description,
        IReadOnlyList<string> DefaultPermissions);

    // Defaults applied ONLY when a role has zero permissions in the DB —
    // see SystemSeeder.SeedPlatformRolePermissionsAsync. This keeps operator
    // customisations sticky: once you've tuned a role via the UI, the seeder
    // never touches it again. super_admin is the exception; it always
    // resolves to the full registry.
    public static readonly IReadOnlyList<PlatformRoleDef> PlatformRoles =
    [
        new("super_admin", "Super Admin", "Full platform access — your team",
            // Placeholder — the seeder treats super_admin specially and gives
            // it the entire registry regardless of what's listed here.
            Array.Empty<string>()),

        new("support_agent", "Support Agent", "Customer support, limited write",
        [
            PlatformPermissions.StatsRead,
            PlatformPermissions.SchoolsRead,
            PlatformPermissions.UsersRead,
            PlatformPermissions.AuditRead,
            PlatformPermissions.Impersonate,
            PlatformPermissions.ContentRead,    // see what announcements are live
            PlatformPermissions.TiersRead,      // needs to know what plans exist
            PlatformPermissions.InvoicesRead,   // triage billing questions
        ]),

        new("billing_manager", "Billing Manager", "Subscription, invoices, M-Pesa subscription",
        [
            PlatformPermissions.StatsRead,
            PlatformPermissions.SchoolsRead,
            PlatformPermissions.SchoolsWrite,   // suspend/reactivate for non-payment
            PlatformPermissions.AuditRead,
            PlatformPermissions.AuditExport,
            PlatformPermissions.ContentRead,
            PlatformPermissions.SubscriptionsRead,
            PlatformPermissions.SubscriptionsWrite,
            PlatformPermissions.TiersRead,
            PlatformPermissions.TiersWrite,     // owns the pricing catalog
            PlatformPermissions.InvoicesRead,
            PlatformPermissions.InvoicesWrite,  // mark-paid / void
        ]),

        new("technical_admin", "Technical Admin", "Infrastructure, Hangfire dashboard",
        [
            PlatformPermissions.StatsRead,
            PlatformPermissions.SchoolsRead,
            PlatformPermissions.UsersRead,
            PlatformPermissions.AuditRead,
            PlatformPermissions.AuditExport,
            PlatformPermissions.RolesRead,
            PlatformPermissions.ContentRead,
        ]),

        new("content_manager", "Content Manager", "Marketing/docs content + system announcements",
        [
            // Content management is this role's primary surface.
            PlatformPermissions.StatsRead,
            PlatformPermissions.SchoolsRead,    // context when drafting announcements
            PlatformPermissions.ContentRead,
            PlatformPermissions.ContentWrite,
        ]),
    ];
}
