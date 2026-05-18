using System.Text.Json.Serialization;

namespace Soma.Modules.Platform.Entities;

// Wire format is the enum name verbatim so the platform-admin UI can use the
// same `'Default' | 'ForceDisabled' | 'ForceEnabled'` shape it stores in the
// Postgres `state` column. Other enums in the codebase serialize as ints
// because they don't have a public-API surface that needs to be stable.
[JsonConverter(typeof(JsonStringEnumConverter<FeatureOverrideState>))]
public enum FeatureOverrideState
{
    Default,
    ForceDisabled,
    ForceEnabled,
}
