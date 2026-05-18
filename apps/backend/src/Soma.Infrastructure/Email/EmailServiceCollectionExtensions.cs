using Microsoft.Extensions.DependencyInjection;
using Soma.Common.Email;

namespace Soma.Infrastructure.Email;

public static class EmailServiceCollectionExtensions
{
    public static IServiceCollection AddSomaEmail(this IServiceCollection services)
    {
        // Logging stub until Phase 11 wires Resend. Services depend on
        // IEmailSender; swap the registration in production.
        services.AddSingleton<IEmailSender, LoggingEmailSender>();
        return services;
    }
}
