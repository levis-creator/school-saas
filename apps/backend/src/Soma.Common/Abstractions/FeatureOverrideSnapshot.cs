namespace Soma.Common.Abstractions;

// Immutable view of the global feature-override table at a point in time.
// ForcedOff maps the feature code to its admin-set maintenance message
// (may be null/empty if the admin didn't supply one). ForcedOn is the set
// of codes granted regardless of subscription tier.
//
// The two collections are mutually exclusive per the FluentValidation rule
// on the admin endpoint, but consumers should treat ForcedOff as winning
// over ForcedOn if both ever contain the same code (defence in depth).
public sealed record FeatureOverrideSnapshot(
    IReadOnlyDictionary<string, string?> ForcedOff,
    IReadOnlySet<string> ForcedOn)
{
    public static readonly FeatureOverrideSnapshot Empty = new(
        new Dictionary<string, string?>(),
        new HashSet<string>());
}
