using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IPlatformFeatureOverridesService
{
    Task<IReadOnlyList<FeatureOverrideDto>> ListAsync(CancellationToken ct = default);

    Task<FeatureOverrideDto> UpdateAsync(
        string featureCode,
        UpdateFeatureOverrideDto request,
        Guid actingUserId,
        CancellationToken ct = default);
}
