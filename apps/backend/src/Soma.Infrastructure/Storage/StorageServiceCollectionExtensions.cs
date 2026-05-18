using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Soma.Infrastructure.Storage;

public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddSomaStorage(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<LocalStorageOptions>(config.GetSection("Storage:Local"));
        // R2StorageService will be registered behind a configuration switch in
        // Phase 16. For now LocalStorageService is the only implementation.
        services.AddSingleton<IStorageService, LocalStorageService>();
        return services;
    }
}
