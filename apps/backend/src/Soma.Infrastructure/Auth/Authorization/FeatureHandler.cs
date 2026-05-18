using Microsoft.AspNetCore.Authorization;
using Soma.Common.Abstractions;
using Soma.Common.Auth;

namespace Soma.Infrastructure.Auth.Authorization;

// Resolves Feature:* policies against (a) the JWT claim set baked at login by
// PermissionResolver and (b) the live global-override snapshot. The override
// snapshot lets a platform admin kill or force-on a feature without waiting
// for the user's JWT to refresh (≤15 min access-token TTL).
//
// Precedence: ForcedOff > tier-grant ∨ ForcedOn. A ForcedOff feature ALWAYS
// fails, even when the JWT claim is present, and the failure carries a
// FeatureKilledFailureReason so the result handler can return 503 instead of
// the default 402.
public sealed class FeatureHandler : AuthorizationHandler<FeatureRequirement>
{
    private readonly IFeatureOverrideProvider _overrides;

    public FeatureHandler(IFeatureOverrideProvider overrides)
    {
        _overrides = overrides;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FeatureRequirement requirement)
    {
        var snapshot = await _overrides.GetSnapshotAsync();

        if (snapshot.ForcedOff.TryGetValue(requirement.Feature, out var maintenanceMessage))
        {
            context.Fail(new FeatureKilledFailureReason(this, requirement.Feature, maintenanceMessage));
            return;
        }

        if (context.User.HasClaim(SomaJwtClaims.Feature, requirement.Feature)
            || snapshot.ForcedOn.Contains(requirement.Feature))
        {
            context.Succeed(requirement);
        }
    }
}
