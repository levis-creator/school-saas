using System.Reflection;

namespace Soma.Common.Reflection;

// Helper for registries that enumerate public const string fields on a static
// holder class (e.g. SomaPermissions, SomaFeatures) into a deduplicated,
// alphabetised list.
internal static class ConstantStringRegistry
{
    public static IReadOnlyList<string> From(Type holder) =>
        holder.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();
}
