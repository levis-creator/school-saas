using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using Soma.Api.Extensions;
using Soma.Api.Middleware;
using Soma.Common.Auth;
using Soma.Common.Tenancy;
using Soma.Infrastructure.Auth;
using Soma.Infrastructure.BackgroundJobs;
using Soma.Infrastructure.Email;
using Soma.Infrastructure.Observability;
using Soma.Infrastructure.Pdf;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Persistence.Seeders;
using Soma.Infrastructure.Redis;
using Soma.Infrastructure.Storage;
using Soma.Modules.Academics;
using Soma.Modules.Analytics;
using Soma.Modules.Attendance;
using Soma.Modules.Audit;
using Soma.Modules.Billing;
using Soma.Modules.Communications;
using Soma.Modules.Fees;
using Soma.Modules.Identity;
using Soma.Modules.Platform;
using Soma.Modules.Students;
using Soma.Modules.Timetable;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, cfg) => cfg
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("service", "soma-api")
    .Enrich.WithProperty("env", context.HostingEnvironment.EnvironmentName));

builder.Services
    .AddSomaCore()
    .AddSomaControllers()
    .AddSomaOpenApi()
    .AddSomaPersistence(builder.Configuration)
    .AddSomaSeeder(builder.Configuration)
    .AddSomaAuth(builder.Configuration)
    .AddSomaRedis(builder.Configuration)
    .AddSomaStorage(builder.Configuration)
    .AddSomaEmail()
    .AddSomaPdf()
    .AddIdentityModule()
    .AddAuditModule()
    .AddStudentsModule()
    .AddFeesModule()
    .AddAcademicsModule()
    .AddAttendanceModule()
    .AddTimetableModule()
    .AddCommunicationsModule()
    .AddBillingModule()
    .AddPlatformModule()
    .AddAnalyticsModule()
    .AddSomaHealthChecks();

// Background-job class registrations need to be resolvable in tests
// (integration tests invoke the job directly via the DI container without
// the Hangfire server), so we register the job types unconditionally and
// only skip the Hangfire server + dashboard under Testing.
builder.Services.AddScoped<Soma.Infrastructure.BackgroundJobs.Billing.IssueRenewalInvoicesJob>();

// Hangfire spins up a background server that hits Postgres before middleware
// has a chance to resolve the test-overridden connection string, so we skip
// it under the Testing environment. Production and Development both run it.
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddSomaHangfire(builder.Configuration);
}

// CORS — admin.soma.co.ke + frontend subdomains are different origins from
// api.soma.co.ke, so the browser preflights every state-changing request.
// Allowed origins come from config (Cors:AllowedOrigins); never wildcarded
// because we want to keep AllowCredentials available later.
var corsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("SomaCors", policy =>
    {
        policy
            .WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("X-Token-Refresh-Required");
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 240,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
});

var app = builder.Build();

// Migrations are run by a separate job (see LAUNCH.md §3). Seeding is
// idempotent and runs automatically in Development; in other environments
// it's opt-in via SOMA_SEED=true to match the production runbook. Testing
// uses fixtures, never the seeder.
var shouldSeed = !app.Environment.IsEnvironment("Testing")
    && (app.Environment.IsDevelopment()
        || builder.Configuration.GetValue<bool>("SOMA_SEED"));
if (shouldSeed)
{
    using var scope = app.Services.CreateScope();
    if (!app.Environment.IsDevelopment())
    {
        // Refuse to seed with a default/weak/placeholder password — production
        // operators must supply real credentials via Seed__* env vars.
        var seedOptions = scope.ServiceProvider.GetRequiredService<SystemSeederOptions>();
        seedOptions.EnsureSafeForProduction();
    }
    var seeder = scope.ServiceProvider.GetRequiredService<SystemSeeder>();
    await seeder.SeedAsync();
}

// Always-on catalog reconciliation: ensures one feature_overrides row per
// SomaFeatures.* constant. NOT gated by SOMA_SEED — even production must
// run this so a deploy adding new features auto-populates the admin page.
// Skipped under Testing where the fixture controls migrations and tests
// seed their own state.
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var sync = scope.ServiceProvider.GetRequiredService<FeatureOverrideCatalogSync>();
    await sync.SyncAsync();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    // Per §19: every log entry has structured school_id, user_id, correlation_id.
    // CorrelationIdMiddleware pushes correlation_id onto LogContext; the request
    // log line additionally exposes school_id and user_id when known so the
    // request summary is self-contained.
    options.EnrichDiagnosticContext = (diag, http) =>
    {
        if (http.Items["CurrentSchool"] is ResolvedSchool resolved)
        {
            diag.Set("school_id", resolved.Id);
            diag.Set("school_subdomain", resolved.Subdomain);
        }

        var userId = http.User?.FindFirstValue(SomaJwtClaims.Sub)
            ?? http.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            diag.Set("user_id", userId);
        }

        if (http.Items["CorrelationId"] is string corr)
        {
            diag.Set("correlation_id", corr);
        }
    };
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Soma API v1");
        options.RoutePrefix = "swagger";
    });
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseRateLimiter();
app.UseRouting();
app.UseCors("SomaCors");
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthentication();
app.UseMiddleware<UserIdLogEnricherMiddleware>();
app.UseMiddleware<ForceRefreshMiddleware>();
app.UseAuthorization();
app.UseSomaHangfireDashboard();
app.UseSomaRecurringJobs();
app.MapControllers();

// Readiness probes Postgres + Redis so a load balancer can drain traffic when
// dependencies falter. Liveness stays in HealthController (a simple {status:"ok"}
// shape the public/uptime monitors are already wired to). Health-check results
// are written as a small JSON payload listing each component's state.
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = r => r.Tags.Contains(ObservabilityServiceCollectionExtensions.ReadyTag),
    ResponseWriter = ObservabilityResponseWriters.WriteReadinessJson,
});

app.Run();

public partial class Program;
