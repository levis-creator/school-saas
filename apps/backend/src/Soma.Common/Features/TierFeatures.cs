namespace Soma.Common.Features;

// Feature sets per subscription tier from §1 of prompt.md. The DB is the source
// of truth for live tier rows (see SubscriptionTier.Features); this class is
// used only by the seeder so the dev environment matches the canonical layout.
public static class TierFeatures
{
    public static IReadOnlyList<string> Starter { get; } =
    [
        SomaFeatures.Students,
        SomaFeatures.Fees,
        SomaFeatures.Academics,
        SomaFeatures.Attendance,
        SomaFeatures.Timetable,
        SomaFeatures.Reports,
    ];

    public static IReadOnlyList<string> Growth { get; } =
    [
        .. Starter,
        SomaFeatures.Communications,
        SomaFeatures.BulkSms,
        SomaFeatures.AuditLog,
        SomaFeatures.DataExport,
        SomaFeatures.IdCards,
        SomaFeatures.CustomRoles,
    ];

    public static IReadOnlyList<string> Pro { get; } =
    [
        .. Growth,
        SomaFeatures.Analytics,
        SomaFeatures.WhatsApp,
        // Custom domain (e.g. portal.acmeschool.com) is a premium upsell —
        // implementation is deferred until a Pro customer requests setup.
        // Gating it on this tier today lets sales sell it.
        SomaFeatures.CustomDomain,
    ];
}
