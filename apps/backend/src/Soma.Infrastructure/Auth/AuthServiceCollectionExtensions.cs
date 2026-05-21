using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Soma.Common.Abstractions;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Common.Permissions;
using Soma.Infrastructure.Auth.Authorization;
using Soma.Infrastructure.Auth.Features;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Auth.Permissions;
using Soma.Infrastructure.Auth.RefreshTokens;
using Soma.Infrastructure.Auth.Services;
using Soma.Infrastructure.Persistence.Seeders;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth;

public static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddSomaAuth(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtSettings>(config.GetSection("Jwt"));

        AddPasswordHashers(services);
        AddAuthPrimitives(services);
        AddAuthorizationHandlers(services);
        AddIdentityServices(services);
        AddAuthenticationSchemes(services, config);
        AddAuthorizationPolicies(services);

        return services;
    }

    private static void AddPasswordHashers(IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<IPasswordHasher<PlatformUser>, PasswordHasher<PlatformUser>>();
    }

    private static void AddAuthPrimitives(IServiceCollection services)
    {
        services.AddSingleton<IJwtIssuer, JwtIssuer>();
        services.AddScoped<IPermissionResolver, PermissionResolver>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        // Global feature-override provider. Singleton so the in-process cache
        // and Redis pub/sub subscription live for the application lifetime.
        // Resolved manually so the IConnectionMultiplexer is optional — tests
        // and minimal-dev envs that don't register Redis still get a working
        // provider that hits Postgres on every miss.
        services.AddSingleton<IFeatureOverrideProvider>(sp => new RedisFeatureOverrideProvider(
            sp.GetRequiredService<IServiceScopeFactory>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisFeatureOverrideProvider>>(),
            sp.GetService<StackExchange.Redis.IConnectionMultiplexer>()));
        services.AddScoped<FeatureOverrideCatalogSync>();
    }

    private static void AddAuthorizationHandlers(IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, SubdomainMatchHandler>();
        services.AddSingleton<IAuthorizationHandler, FeatureHandler>();
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        services.AddSingleton<IAuthorizationHandler, AnyPermissionHandler>();
        services.AddSingleton<IAuthorizationHandler, PlatformPermissionHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, FeatureAuthorizationResultHandler>();
    }

    // Identity service implementations live in Soma.Infrastructure because they
    // consume SomaDbContext + auth primitives. Their interfaces are owned by
    // the Soma.Modules.Identity module per §3 of prompt.md.
    private static void AddIdentityServices(IServiceCollection services)
    {
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IPlatformIdentityService, PlatformIdentityService>();
        services.AddScoped<IPlatformUsersService, PlatformUsersService>();
        services.AddScoped<IPlatformRolesService, PlatformRolesService>();
        services.AddScoped<ISchoolService, SchoolService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IInvitationAcceptor, InvitationAcceptor>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddSingleton<IInviteTokenFactory, InviteTokenFactory>();
        services.AddScoped<IOnboardingService, OnboardingService>();
        services.AddScoped<Soma.Modules.Audit.Services.IAuditService, Soma.Infrastructure.Audit.AuditService>();
        services.AddScoped<Soma.Modules.Audit.Services.IPlatformAuditService, Soma.Infrastructure.Audit.PlatformAuditService>();
        services.AddScoped<Soma.Modules.Students.Services.IStudentService, Soma.Infrastructure.Students.StudentService>();
        services.AddScoped<Soma.Modules.Students.Services.IGuardianService, Soma.Infrastructure.Students.GuardianService>();
        services.AddScoped<Soma.Modules.Students.Services.IStudentDataScope, Soma.Infrastructure.Students.StudentDataScope>();
        services.AddScoped<Soma.Modules.Fees.Services.IFeesService, Soma.Infrastructure.Fees.FeesService>();
        services.AddScoped<Soma.Modules.Fees.Services.IMpesaCallbackHandler, Soma.Infrastructure.Fees.MpesaCallbackHandler>();
        services.AddSingleton<Soma.Modules.Fees.Mpesa.IDarajaClient, Soma.Infrastructure.Fees.FakeDarajaClient>();
        services.AddScoped<Soma.Modules.Academics.Services.IAcademicsService, Soma.Infrastructure.Academics.AcademicsService>();
        services.AddScoped<Soma.Modules.Attendance.Services.IAttendanceService, Soma.Infrastructure.Attendance.AttendanceService>();
        services.AddScoped<Soma.Modules.Timetable.Services.ITimetableService, Soma.Infrastructure.Timetable.TimetableService>();
        services.AddScoped<Soma.Modules.Communications.Services.ICommunicationsService, Soma.Infrastructure.Communications.CommunicationsService>();
        services.AddSingleton<Soma.Modules.Communications.Sms.ISmsClient, Soma.Infrastructure.Communications.FakeSmsClient>();
        services.AddScoped<Soma.Modules.Billing.Services.IBillingService, Soma.Infrastructure.Billing.BillingService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformSchoolsService, Soma.Infrastructure.Platform.PlatformSchoolsService>();
        services.AddScoped<Soma.Modules.Platform.Services.IImpersonationService, Soma.Infrastructure.Platform.ImpersonationService>();
        services.AddScoped<Soma.Modules.Platform.Services.ISystemAnnouncementsService, Soma.Infrastructure.Platform.SystemAnnouncementsService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformFeatureOverridesService, Soma.Infrastructure.Platform.PlatformFeatureOverridesService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformSchoolFeatureOverridesService, Soma.Infrastructure.Platform.PlatformSchoolFeatureOverridesService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformSubscriptionsService, Soma.Infrastructure.Platform.PlatformSubscriptionsService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformTiersService, Soma.Infrastructure.Platform.PlatformTiersService>();
        services.AddScoped<Soma.Modules.Platform.Services.IPlatformInvoiceService, Soma.Infrastructure.Platform.PlatformInvoicesService>();
        services.AddScoped<Soma.Modules.Identity.Services.ITierCapacityService, Soma.Infrastructure.Auth.Services.TierCapacityService>();
        services.AddScoped<Soma.Modules.Identity.Services.IPlatformMeService, Soma.Infrastructure.Auth.Services.PlatformMeService>();
        services.AddScoped<Soma.Modules.Analytics.Services.IAnalyticsService, Soma.Infrastructure.Analytics.AnalyticsService>();
    }

    private static void AddAuthenticationSchemes(IServiceCollection services, IConfiguration config)
    {
        var jwt = config.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

        services
            .AddAuthentication()
            .AddJwtBearer(SomaAuthSchemes.School, opts => ConfigureBearer(opts, jwt.School))
            .AddJwtBearer(SomaAuthSchemes.Platform, opts => ConfigureBearer(opts, jwt.Platform));
    }

    private static void ConfigureBearer(JwtBearerOptions opts, JwtSchemeSettings scheme)
    {
        // Preserve JWT claim names as-issued ("sub", "school_id", etc.) so the
        // middleware and controllers can read them directly without going through
        // the legacy XML schema URIs.
        opts.MapInboundClaims = false;
        opts.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = scheme.Issuer,
            ValidAudience = scheme.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(scheme.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Sub,
        };
    }

    private static void AddAuthorizationPolicies(IServiceCollection services)
    {
        services.AddAuthorization(opts =>
        {
            opts.AddPolicy("SubdomainMatch", p => p.AddRequirements(new SubdomainMatchRequirement()));

            foreach (var permission in SomaPermissionRegistry.All)
            {
                opts.AddPolicy($"Permission:{permission}", p => p.AddRequirements(new PermissionRequirement(permission)));
            }

            // Any-of student read scopes — see StudentsPolicies.ReadAny.
            opts.AddPolicy(Soma.Modules.Students.Permissions.StudentsPolicies.ReadAny, p =>
                p.AddRequirements(new AnyPermissionRequirement(
                [
                    SomaPermissions.StudentsRead,
                    SomaPermissions.StudentsReadOwn,
                    SomaPermissions.StudentsReadChildren,
                ])));

            foreach (var permission in PlatformPermissionRegistry.All)
            {
                opts.AddPolicy(
                    $"PlatformPermission:{permission}",
                    p => p
                        .AddAuthenticationSchemes(SomaAuthSchemes.Platform)
                        .RequireAuthenticatedUser()
                        .AddRequirements(new PlatformPermissionRequirement(permission)));
            }

            foreach (var feature in SomaFeatureRegistry.All)
            {
                opts.AddPolicy($"Feature:{feature}", p => p.AddRequirements(new FeatureRequirement(feature)));
            }
        });
    }
}
