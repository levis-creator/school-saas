using Soma.Common.Abstractions;

namespace Soma.Modules.Platform.Entities;

// Platform-wide override that wins over per-tier feature gating. One row per
// feature code in SomaFeatures; the startup catalog sync guarantees existence.
// State=Default means "use the tier's feature list as-is". ForceDisabled is
// the kill switch (returns 503 with MaintenanceMessage). ForceEnabled grants
// the feature regardless of tier.
public class FeatureOverride : IAuditable
{
    public Guid Id { get; set; }
    public string FeatureCode { get; set; } = null!;
    public FeatureOverrideState State { get; set; }
    public string? MaintenanceMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public uint Xmin { get; set; }
}
