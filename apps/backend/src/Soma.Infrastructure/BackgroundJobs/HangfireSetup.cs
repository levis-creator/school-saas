using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Soma.Infrastructure.BackgroundJobs.Billing;

namespace Soma.Infrastructure.BackgroundJobs;

public static class HangfireSetup
{
    // East Africa Time, UTC+3, no DST — recurring jobs use this so cron
    // expressions express EAT clock time (e.g. "every weekday at 6 AM" means
    // 6 AM in Nairobi, not UTC).
    public static TimeZoneInfo NairobiTimeZone => TimeZoneInfo.FindSystemTimeZoneById("Africa/Nairobi");

    public static IServiceCollection AddSomaHangfire(this IServiceCollection services, IConfiguration config)
    {
        // Job class is registered unconditionally so integration tests can
        // resolve and invoke it directly via the DI container — the test env
        // skips the Hangfire server itself but still needs the job's deps.
        services.AddScoped<IssueRenewalInvoicesJob>();

        var conn = config.GetConnectionString("SomaMigrations")
                   ?? config.GetConnectionString("Soma");

        if (string.IsNullOrWhiteSpace(conn))
        {
            // Tests without a Postgres connection skip the Hangfire server +
            // dashboard; the job class above is still resolvable.
            return services;
        }

        services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(conn)));

        services.AddHangfireServer(opts =>
        {
            opts.Queues = ["default"];
            opts.WorkerCount = Environment.ProcessorCount;
            opts.SchedulePollingInterval = TimeSpan.FromSeconds(10);
        });

        return services;
    }

    // Registers the platform's recurring jobs. Called from Program.cs after
    // the app is built so JobStorage is available. Safe to call even when
    // Hangfire was skipped (no JobStorage registered → no-op).
    public static IApplicationBuilder UseSomaRecurringJobs(this WebApplication app)
    {
        if (app.Services.GetService(typeof(JobStorage)) is null)
        {
            return app;
        }

        // 02:00 EAT daily — quiet for schools, leaves the morning free for
        // operators to triage any new Overdue invoices.
        RecurringJob.AddOrUpdate<IssueRenewalInvoicesJob>(
            IssueRenewalInvoicesJob.JobId,
            job => job.ExecuteAsync(CancellationToken.None),
            "0 2 * * *",
            new RecurringJobOptions { TimeZone = NairobiTimeZone });

        return app;
    }
}
