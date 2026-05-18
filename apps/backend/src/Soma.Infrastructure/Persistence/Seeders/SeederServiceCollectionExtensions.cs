using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Soma.Infrastructure.Persistence.Seeders;

public static class SeederServiceCollectionExtensions
{
    public static IServiceCollection AddSomaSeeder(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection("Seed");
        var options = section.Get<SystemSeederOptions>() ?? new SystemSeederOptions();
        services.AddSingleton(options);
        // PasswordHasher<T> registrations live in AddSomaAuth.
        services.AddScoped<SystemSeeder>();
        return services;
    }
}
