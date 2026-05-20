using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IPlatformSchoolFeatureOverridesService
{
    // Returns one DTO per code in SomaFeatureRegistry.All. Codes with no row
    // for the given school are returned with State=Default and null timestamps
    // so the UI can render the full catalog without merging two lists.
    Task<IReadOnlyList<SchoolFeatureOverrideDto>> ListAsync(Guid schoolId, CancellationToken ct = default);

    // Upsert: ForceDisabled stores or updates a row, Default deletes the row
    // (per-school Default is row absence, mirroring SchoolRoleOverride).
    Task<SchoolFeatureOverrideDto> UpsertAsync(
        Guid schoolId,
        string featureCode,
        UpsertSchoolFeatureOverrideDto request,
        Guid actingUserId,
        CancellationToken ct = default);
}
