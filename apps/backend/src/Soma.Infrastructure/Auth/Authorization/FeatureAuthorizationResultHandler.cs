using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace Soma.Infrastructure.Auth.Authorization;

// Two outcomes are special-cased over the default 403:
//
// 1) FeatureKilledFailureReason → 503 Service Unavailable with the admin's
//    maintenance message. Set by FeatureHandler when the platform admin has
//    globally disabled the feature. The X-Feature-Status header lets the
//    frontend show a maintenance banner instead of an upgrade prompt.
//
// 2) Unsatisfied FeatureRequirement (no kill, no claim, no ForcedOn) → 402
//    Payment Required with the missing feature in X-Upgrade-Feature, so the
//    frontend can route the user to /upgrade.
//
// Anything else falls through to the default 401 / 403 handler.
public sealed class FeatureAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult result)
    {
        if (result.Forbidden && result.AuthorizationFailure is not null)
        {
            var killed = result.AuthorizationFailure.FailureReasons
                .OfType<FeatureKilledFailureReason>()
                .FirstOrDefault();
            if (killed is not null)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                context.Response.Headers["X-Feature-Status"] = "disabled";
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "feature_unavailable",
                    feature = killed.Feature,
                    message = killed.MaintenanceMessage,
                });
                return;
            }

            var featureReq = result.AuthorizationFailure.FailedRequirements
                .OfType<FeatureRequirement>()
                .FirstOrDefault();
            if (featureReq is not null)
            {
                context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                context.Response.Headers["X-Upgrade-Feature"] = featureReq.Feature;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "feature_not_available",
                    feature = featureReq.Feature,
                    upgrade_url = "/upgrade",
                });
                return;
            }
        }

        await _default.HandleAsync(next, context, policy, result);
    }
}
