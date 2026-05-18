using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Serilog.Context;
using Soma.Common.Tenancy;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Tenancy;
using Soma.Modules.Identity.Entities;

namespace Soma.Api.Middleware;

public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly TenancyOptions _options;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(
        RequestDelegate next,
        IMemoryCache cache,
        IOptions<TenancyOptions> options,
        ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context, SomaDbContext db, CurrentSchoolHolder holder)
    {
        var host = context.Request.Host.Host;
        var subdomain = ExtractSubdomain(host);

        if (subdomain is null || IsReserved(subdomain))
        {
            await _next(context);
            return;
        }

        var school = await _cache.GetOrCreateAsync($"school:{subdomain}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.CacheMinutes);

            return await db.Schools
                .Where(s => s.Subdomain == subdomain && s.Status == SchoolStatus.Active)
                .Select(s => new SchoolLookupRow(s.Id, s.Subdomain, s.Name, s.Status))
                .FirstOrDefaultAsync();
        });

        if (school is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsJsonAsync(new { error = "school_not_found", subdomain });
            return;
        }

        var tierSlug = await ResolveTierSlugAsync(db, school.Id);
        var resolved = new ResolvedSchool(school.Id, school.Subdomain, school.Name, tierSlug, school.Status.ToString());

        holder.Set(resolved);
        context.Items["CurrentSchool"] = resolved;

        using (LogContext.PushProperty("school_id", resolved.Id))
        {
            await _next(context);
        }
    }

    private static async Task<string> ResolveTierSlugAsync(SomaDbContext db, Guid schoolId)
    {
        var slug = await db.SchoolSubscriptions
            .Where(s => s.SchoolId == schoolId)
            .OrderByDescending(s => s.StartedAt)
            .Join(db.SubscriptionTiers,
                s => s.TierId,
                t => t.Id,
                (_, t) => t.Slug)
            .FirstOrDefaultAsync();
        return slug ?? "starter";
    }

    private string? ExtractSubdomain(string host)
    {
        var baseDomain = _options.BaseDomain;
        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(baseDomain))
        {
            return null;
        }

        var hostNoPort = host.Split(':')[0].ToLowerInvariant();

        if (hostNoPort == baseDomain || hostNoPort == "localhost")
        {
            return null;
        }

        var suffix = "." + baseDomain;
        if (hostNoPort.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            var sub = hostNoPort[..^suffix.Length];
            return sub.Length == 0 ? null : sub;
        }

        return null;
    }

    private bool IsReserved(string subdomain) =>
        _options.ReservedSubdomains.Any(r => string.Equals(r, subdomain, StringComparison.OrdinalIgnoreCase));

    private sealed record SchoolLookupRow(Guid Id, string Subdomain, string Name, SchoolStatus Status);
}
