namespace Soma.Common.Abstractions;

public interface ICurrentSchool
{
    Guid Id { get; }
    string Subdomain { get; }
    string Name { get; }
    string SubscriptionTierSlug { get; }
    bool IsResolved { get; }
}
