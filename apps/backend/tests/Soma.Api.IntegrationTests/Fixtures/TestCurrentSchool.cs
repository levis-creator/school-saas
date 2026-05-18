using Soma.Common.Abstractions;

namespace Soma.Api.IntegrationTests.Fixtures;

public sealed class TestCurrentSchool : ICurrentSchool
{
    public TestCurrentSchool(Guid id, string subdomain = "test", string name = "Test", string tier = "starter")
    {
        Id = id;
        Subdomain = subdomain;
        Name = name;
        SubscriptionTierSlug = tier;
        IsResolved = id != Guid.Empty;
    }

    public Guid Id { get; }
    public string Subdomain { get; }
    public string Name { get; }
    public string SubscriptionTierSlug { get; }
    public bool IsResolved { get; }
}
