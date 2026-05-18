using Microsoft.Extensions.DependencyInjection;

namespace Soma.Modules.Academics;

public static class AcademicsModule
{
    public static IServiceCollection AddAcademicsModule(this IServiceCollection services)
    {
        // Concrete IAcademicsService lives in Soma.Infrastructure.
        return services;
    }
}
