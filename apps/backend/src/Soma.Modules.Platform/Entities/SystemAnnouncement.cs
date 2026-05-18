using Soma.Common.Abstractions;

namespace Soma.Modules.Platform.Entities;

// Platform-wide announcement managed by `content_manager` operators. NOT
// tenant-scoped (no SchoolId) — these surface across every school dashboard
// and the admin app.
//
// `IsActive=false` lets an operator draft an announcement before publishing,
// or pull one without deleting it. The public read endpoint also filters by
// StartsAt/EndsAt so a future-dated announcement isn't visible yet.
public class SystemAnnouncement : IAuditable
{
    public Guid Id { get; set; }
    public AnnouncementSeverity Severity { get; set; }
    public AnnouncementAudience Audience { get; set; }
    public string Message { get; set; } = null!;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
