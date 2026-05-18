namespace Soma.Modules.Platform.Entities;

// Which surface should render the announcement.
//   - All     → admin app + every school dashboard
//   - Schools → school dashboards only (typical: "M-Pesa is degraded")
//   - Admins  → platform admin operators only (typical: "Internal maintenance")
//
// The public read endpoint filters server-side; Admins announcements are
// never exposed publicly even if requested.
public enum AnnouncementAudience
{
    All,
    Schools,
    Admins,
}
