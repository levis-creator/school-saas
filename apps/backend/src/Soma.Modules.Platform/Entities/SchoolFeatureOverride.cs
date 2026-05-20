using Soma.Common.Abstractions;

namespace Soma.Modules.Platform.Entities;

// Per-school disable of a feature. Stored as a sparse table — only schools
// with an active override have a row; the absence of a row means "inherit from
// global override + tier" (logical Default).
//
// State is restricted to {Default, ForceDisabled} by the admin write-side
// validator. Default is encoded by deleting the row, so any row present in
// the table represents an active disable.
//
// Lives on PlatformDbContext (BYPASSRLS) — not ITenantScoped because the
// feature-override provider needs to read across all schools to build a
// single snapshot.
public class SchoolFeatureOverride : IAuditable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string FeatureCode { get; set; } = null!;
    public FeatureOverrideState State { get; set; }
    public string? MaintenanceMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
