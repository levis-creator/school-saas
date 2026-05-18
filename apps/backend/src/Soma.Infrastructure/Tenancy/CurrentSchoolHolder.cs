using Soma.Common.Abstractions;
using Soma.Common.Tenancy;

namespace Soma.Infrastructure.Tenancy;

public sealed class CurrentSchoolHolder : ICurrentSchool
{
    private ResolvedSchool? _school;

    public Guid Id => _school?.Id ?? Guid.Empty;
    public string Subdomain => _school?.Subdomain ?? string.Empty;
    public string Name => _school?.Name ?? string.Empty;
    public string SubscriptionTierSlug => _school?.SubscriptionTierSlug ?? string.Empty;
    public bool IsResolved => _school is not null;

    public ResolvedSchool? Resolved => _school;

    public void Set(ResolvedSchool school) => _school = school;
    public void Clear() => _school = null;
}
