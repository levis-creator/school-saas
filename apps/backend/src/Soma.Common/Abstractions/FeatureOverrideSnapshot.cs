namespace Soma.Common.Abstractions;

// Immutable view of the feature-override tables at a point in time.
//
// Global layer:
//   ForcedOff maps the feature code to its admin-set maintenance message
//   (may be null/empty if the admin didn't supply one). ForcedOn is the set
//   of codes granted regardless of subscription tier.
//   The two collections are mutually exclusive per the FluentValidation rule
//   on the admin endpoint, but consumers should treat ForcedOff as winning
//   over ForcedOn if both ever contain the same code (defence in depth).
//
// Per-school layer:
//   ForcedOffPerSchool maps a school's id to its disabled feature codes and
//   per-school maintenance messages. Restricted to disables (the admin write
//   surface forbids per-school force-enable). When a school appears in this
//   map AND the feature is globally ForcedOff, the per-school message takes
//   precedence in the response.
public sealed record FeatureOverrideSnapshot(
    IReadOnlyDictionary<string, string?> ForcedOff,
    IReadOnlySet<string> ForcedOn,
    IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string?>> ForcedOffPerSchool)
{
    public static readonly FeatureOverrideSnapshot Empty = new(
        new Dictionary<string, string?>(),
        new HashSet<string>(),
        new Dictionary<Guid, IReadOnlyDictionary<string, string?>>());

    // Returns the per-school disable message for the given school + code, or
    // null if the feature is not disabled per-school. A null *value* in the
    // returned tuple means "disabled, but admin didn't supply a message".
    public bool TryGetSchoolDisable(Guid schoolId, string featureCode, out string? message)
    {
        message = null;
        if (ForcedOffPerSchool.TryGetValue(schoolId, out var map)
            && map.TryGetValue(featureCode, out var msg))
        {
            message = msg;
            return true;
        }
        return false;
    }
}
