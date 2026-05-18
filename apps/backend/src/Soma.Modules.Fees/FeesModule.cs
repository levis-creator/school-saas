using Microsoft.Extensions.DependencyInjection;

namespace Soma.Modules.Fees;

public static class FeesModule
{
    public static IServiceCollection AddFeesModule(this IServiceCollection services)
    {
        // Concrete IFeesService, IMpesaCallbackHandler, IDarajaClient live in
        // Soma.Infrastructure (they touch SomaDbContext + HttpClient).
        return services;
    }
}
