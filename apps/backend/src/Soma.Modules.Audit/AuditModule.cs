using Microsoft.Extensions.DependencyInjection;

namespace Soma.Modules.Audit;

public static class AuditModule
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services)
    {
        // The module exports entities + controllers + service contract; the
        // concrete IAuditService implementation lives in Soma.Infrastructure
        // because it touches SomaDbContext directly.
        return services;
    }
}
