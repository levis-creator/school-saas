using Soma.Common.Reflection;

namespace Soma.Common.Features;

public static class SomaFeatureRegistry
{
    public static IReadOnlyList<string> All { get; } = ConstantStringRegistry.From(typeof(SomaFeatures));
}
