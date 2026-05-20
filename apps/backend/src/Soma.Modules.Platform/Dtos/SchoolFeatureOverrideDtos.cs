using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Dtos;

// One DTO per row in SomaFeatureRegistry.All — the list endpoint synthesises
// Default rows for codes that have no per-school record, so the UI always
// sees the full feature catalog.
public sealed record SchoolFeatureOverrideDto(
    string FeatureCode,
    FeatureOverrideState State,
    string? MaintenanceMessage,
    DateTimeOffset? UpdatedAt,
    Guid? UpdatedBy);

// Per-school write surface restricts state to {Default, ForceDisabled}.
// Default is the "delete the row" signal — see UpsertSchoolFeatureOverrideDtoValidator.
public sealed record UpsertSchoolFeatureOverrideDto(
    FeatureOverrideState State,
    string? MaintenanceMessage);
