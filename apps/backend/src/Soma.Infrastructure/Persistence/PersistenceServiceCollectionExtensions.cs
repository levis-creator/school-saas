using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Soma.Common.Abstractions;
using Soma.Common.Tenancy;
using Soma.Infrastructure.Persistence.Interceptors;
using Soma.Infrastructure.Tenancy;

namespace Soma.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddSomaPersistence(this IServiceCollection services, IConfiguration config)
    {
        var somaConn = config.GetConnectionString("Soma")
            ?? throw new InvalidOperationException("Connection string 'Soma' is not configured.");
        var platformConn = config.GetConnectionString("SomaPlatform")
            ?? throw new InvalidOperationException("Connection string 'SomaPlatform' is not configured.");

        services.Configure<TenancyOptions>(config.GetSection("Tenancy"));
        services.AddScoped<CurrentSchoolHolder>();
        services.AddScoped<ICurrentSchool>(sp => sp.GetRequiredService<CurrentSchoolHolder>());

        services.AddScoped<TenantSessionInterceptor>();
        services.AddScoped<AuditInterceptor>();
        services.AddScoped<SoftDeleteInterceptor>();
        services.AddScoped<AuditLogInterceptor>();

        services.AddDbContext<SomaDbContext>((sp, opts) =>
        {
            opts.UseNpgsql(somaConn, npg =>
            {
                npg.MigrationsAssembly(typeof(SomaDbContext).Assembly.GetName().Name);
                // Retry transient socket / DNS failures so the API survives
                // postgres restarting (compose-up race, host network blip,
                // PaaS rolling restart). Without this, the seeder on startup
                // crashes the entire process on the first connection hiccup.
                npg.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });
            opts.UseSnakeCaseNamingConvention();
            // The dynamic tenant query filter trips EF 10's runtime pending-model
            // check; the dotnet-ef CLI is the source of truth for migrations.
            opts.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
            opts.AddInterceptors(
                sp.GetRequiredService<TenantSessionInterceptor>(),
                sp.GetRequiredService<AuditInterceptor>(),
                sp.GetRequiredService<SoftDeleteInterceptor>(),
                sp.GetRequiredService<AuditLogInterceptor>());
        });

        services.AddDbContext<PlatformDbContext>(opts =>
        {
            opts.UseNpgsql(platformConn, npg =>
            {
                npg.MigrationsAssembly(typeof(PlatformDbContext).Assembly.GetName().Name);
                npg.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });
            opts.UseSnakeCaseNamingConvention();
            opts.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        return services;
    }
}
