using FluentValidation;
using Soma.Api.Filters;
using Soma.Common.Abstractions;

namespace Soma.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSomaCore(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        return services;
    }

    public static IServiceCollection AddSomaControllers(this IServiceCollection services)
    {
        services.AddScoped<ValidationFilter>();
        services
            .AddControllers(options =>
            {
                options.Filters.AddService<ValidationFilter>();
            });
        services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);
        services.AddProblemDetails();
        return services;
    }

    public static IServiceCollection AddSomaOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi();
        return services;
    }
}
