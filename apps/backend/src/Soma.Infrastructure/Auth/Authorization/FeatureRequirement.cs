using Microsoft.AspNetCore.Authorization;

namespace Soma.Infrastructure.Auth.Authorization;

public sealed class FeatureRequirement : IAuthorizationRequirement
{
    public FeatureRequirement(string feature)
    {
        Feature = feature;
    }

    public string Feature { get; }
}
