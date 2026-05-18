namespace Soma.Common.Tenancy;

public sealed record ResolvedSchool(
    Guid Id,
    string Subdomain,
    string Name,
    string SubscriptionTierSlug,
    string Status);
