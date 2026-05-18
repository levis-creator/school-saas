using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Soma.Infrastructure.Redis;

public static class RedisServiceCollectionExtensions
{
    // Redis is optional — when no connection string is configured (tests, early
    // dev), the middleware that depends on it (ForceRefreshMiddleware) becomes
    // a no-op rather than failing the request.
    public static IServiceCollection AddSomaRedis(this IServiceCollection services, IConfiguration config)
    {
        var conn = config.GetSection("Redis")["ConnectionString"];
        if (string.IsNullOrWhiteSpace(conn))
        {
            return services;
        }

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var opts = ConfigurationOptions.Parse(conn);
            opts.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(opts);
        });
        return services;
    }
}
