using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Soma.Modules.Platform.Validators;

namespace Soma.Modules.Platform;

public static class PlatformModule
{
    public static IServiceCollection AddPlatformModule(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<UpdateFeatureOverrideDtoValidator>();
        return services;
    }
}
