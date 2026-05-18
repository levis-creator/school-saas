namespace Soma.Common.Exceptions;

// 409 — surfaced when a creation/reactivation would push a school over its
// subscription tier's cap. Carries enough structured metadata that the
// frontend can render an actionable message ("Your Starter plan allows 200
// students; you currently have 200. Upgrade to add more.") without parsing
// the human-readable text.
public sealed class TierCapacityExceededException : ConflictException
{
    public string CapacityType { get; }
    public int CurrentCount { get; }
    public int Limit { get; }
    public string TierSlug { get; }
    public string TierName { get; }

    public TierCapacityExceededException(
        string capacityType,
        int currentCount,
        int limit,
        string tierSlug,
        string tierName,
        string message)
        : base("tier_capacity_exceeded", message)
    {
        CapacityType = capacityType;
        CurrentCount = currentCount;
        Limit = limit;
        TierSlug = tierSlug;
        TierName = tierName;
    }

    public override IReadOnlyDictionary<string, object?> GetExtensions() =>
        new Dictionary<string, object?>
        {
            ["capacity_type"] = CapacityType,
            ["current"] = CurrentCount,
            ["limit"] = Limit,
            ["tier_slug"] = TierSlug,
            ["tier_name"] = TierName,
        };
}
