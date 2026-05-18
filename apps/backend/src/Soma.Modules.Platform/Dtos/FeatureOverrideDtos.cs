using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Dtos;

public sealed record FeatureOverrideDto(
    string FeatureCode,
    FeatureOverrideState State,
    string? MaintenanceMessage,
    DateTimeOffset? UpdatedAt,
    Guid? UpdatedBy)
{
    public static FeatureOverrideDto From(FeatureOverride entity) => new(
        entity.FeatureCode,
        entity.State,
        entity.MaintenanceMessage,
        entity.UpdatedAt,
        entity.UpdatedBy);
}

public sealed record UpdateFeatureOverrideDto(
    FeatureOverrideState State,
    string? MaintenanceMessage);
