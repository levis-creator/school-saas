using Microsoft.Extensions.DependencyInjection;

namespace Soma.Modules.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        // The Identity module exports controllers, DTOs, and service contracts.
        // Concrete IIdentityService / IPlatformIdentityService implementations
        // live in Soma.Infrastructure.Auth.Services and are wired by AddSomaAuth.
        return services;
    }
}
