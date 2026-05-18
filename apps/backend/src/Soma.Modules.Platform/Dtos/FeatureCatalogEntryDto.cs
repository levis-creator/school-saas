namespace Soma.Modules.Platform.Dtos;

// The set of feature codes a tier can include. Sourced from SomaFeatureRegistry
// so adding a new SomaFeatures.* constant auto-surfaces it in the tier editor.
public sealed record FeatureCatalogEntryDto(
    string Code,
    string Label);
