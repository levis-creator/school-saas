using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Soma.Infrastructure.Observability;

// Emits a compact JSON readiness payload that listing each check, e.g.:
//   { "status": "Healthy", "checks": [ {"name":"postgres","status":"Healthy"}, ... ] }
// Both load balancers and humans can parse this — uptime monitors typically
// only inspect the HTTP status code, while debugging needs the per-check view.
public static class ObservabilityResponseWriters
{
    public static Task WriteReadinessJson(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            total_duration_ms = (int)report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration_ms = (int)e.Value.Duration.TotalMilliseconds,
            }),
        };

        return JsonSerializer.SerializeAsync(context.Response.Body, payload);
    }
}
