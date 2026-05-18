using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Soma.Infrastructure.Observability;

public static class ObservabilityServiceCollectionExtensions
{
    // Liveness ("is the process up?") needs no dependencies — it's the
    // default empty HealthChecks pipeline tagged "live". Readiness ("can we
    // serve traffic?") additionally probes Postgres and Redis.
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    public static IServiceCollection AddSomaHealthChecks(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag])
            .AddCheck<PostgresHealthCheck>("postgres", tags: [ReadyTag])
            .AddCheck<RedisHealthCheck>("redis", tags: [ReadyTag]);
        return services;
    }
}
