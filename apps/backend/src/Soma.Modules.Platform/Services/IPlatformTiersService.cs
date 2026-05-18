using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

// CRUD over the subscription tier *catalog*. Distinct from
// IPlatformSubscriptionsService which manages per-school assignments — that
// service still exposes ListTiersAsync for the subscription dialog's read path.
public interface IPlatformTiersService
{
    // includeInactive defaults to false so the catalog dropdowns the rest of the
    // app uses don't accidentally show retired plans. The admin list view passes
    // includeInactive=true.
    Task<IReadOnlyList<PlatformTierDto>> ListAsync(bool includeInactive, CancellationToken ct = default);

    Task<PlatformTierDto?> GetAsync(Guid id, CancellationToken ct = default);

    Task<PlatformTierDto> CreateAsync(CreateTierDto request, CancellationToken ct = default);

    Task<PlatformTierDto> UpdateAsync(Guid id, UpdateTierDto request, CancellationToken ct = default);

    // Activate / deactivate is split into two methods (rather than a single
    // SetActive(bool)) so the audit trail records a meaningful intent and the
    // controller can route them to /activate and /deactivate verbs.
    Task<PlatformTierDto> ActivateAsync(Guid id, CancellationToken ct = default);

    Task<PlatformTierDto> DeactivateAsync(Guid id, CancellationToken ct = default);

    // Source of truth for the switch-list in the tier editor. Returns one entry
    // per code in SomaFeatureRegistry; labels are humanised from the code so new
    // SomaFeatures.* constants surface immediately without a config change.
    IReadOnlyList<FeatureCatalogEntryDto> ListFeatureCatalog();
}
