using Microsoft.AspNetCore.Authorization;

namespace Soma.Infrastructure.Auth.Authorization;

// Carried on AuthorizationResult when a Feature:* policy fails because the
// platform admin has globally disabled the feature (kill switch). Picked up by
// FeatureAuthorizationResultHandler to emit 503 + maintenance message instead
// of the default 402 "upgrade required" response.
public sealed class FeatureKilledFailureReason : AuthorizationFailureReason
{
    public FeatureKilledFailureReason(IAuthorizationHandler handler, string feature, string? maintenanceMessage)
        : base(handler, $"Feature '{feature}' is globally disabled.")
    {
        Feature = feature;
        MaintenanceMessage = maintenanceMessage;
    }

    public string Feature { get; }
    public string? MaintenanceMessage { get; }
}
