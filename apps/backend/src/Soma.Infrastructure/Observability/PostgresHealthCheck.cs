using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Soma.Infrastructure.Persistence;

namespace Soma.Infrastructure.Observability;

// Issues SELECT 1 against the platform context (BYPASSRLS) so the probe does
// not depend on a tenant being in scope. A failure here means the API cannot
// service any request.
internal sealed class PostgresHealthCheck : IHealthCheck
{
    private readonly PlatformDbContext _db;

    public PostgresHealthCheck(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("postgres reachable")
                : HealthCheckResult.Unhealthy("postgres unreachable");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("postgres error", ex);
        }
    }
}
