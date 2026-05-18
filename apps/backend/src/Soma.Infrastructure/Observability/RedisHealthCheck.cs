using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Soma.Infrastructure.Observability;

// Redis is optional — when no multiplexer is registered (tests / minimal dev
// stack), the readiness probe reports Degraded rather than Unhealthy so the
// API stays serving requests that don't need force-refresh signalling.
internal sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer? _redis;

    public RedisHealthCheck(IConnectionMultiplexer? redis = null)
    {
        _redis = redis;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (_redis is null)
        {
            return HealthCheckResult.Degraded("redis not configured");
        }

        try
        {
            var pong = await _redis.GetDatabase().PingAsync();
            return pong.TotalMilliseconds < 1000
                ? HealthCheckResult.Healthy($"redis reachable ({(int)pong.TotalMilliseconds} ms)")
                : HealthCheckResult.Degraded($"redis slow ({(int)pong.TotalMilliseconds} ms)");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("redis error", ex);
        }
    }
}
