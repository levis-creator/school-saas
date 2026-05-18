namespace Soma.Api.Middleware;

// Defence-in-depth HTTP response headers. The browser already mostly enforces
// these for any cross-origin context (the API is consumed by the Nuxt apps on
// soma.co.ke / *.soma.co.ke), but setting them explicitly protects against
// clickjacking, MIME sniffing, referrer leakage, and feature abuse if a
// rogue page ever embeds the API directly.
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _isHttps;

    public SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment env)
    {
        _next = next;
        // HSTS only makes sense over HTTPS; in dev (HTTP on lvh.me) browsers
        // would error on it. Production + Staging are behind TLS-terminating
        // proxies, so the API itself sees HTTP — we key off the environment
        // name rather than HttpRequest.IsHttps to honour that proxying.
        _isHttps = !env.IsDevelopment() && !env.IsEnvironment("Testing");
    }

    public async Task Invoke(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.TryAdd("X-Content-Type-Options", "nosniff");
            headers.TryAdd("X-Frame-Options", "DENY");
            headers.TryAdd("Referrer-Policy", "no-referrer");
            headers.TryAdd("Permissions-Policy",
                "accelerometer=(), camera=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()");
            headers.Remove("X-Powered-By");
            headers.Remove("Server");

            if (_isHttps)
            {
                // 6 months — long enough to matter, short enough that a bad
                // rollout can be recovered within a release cycle.
                headers.TryAdd("Strict-Transport-Security", "max-age=15552000; includeSubDomains");
            }

            return Task.CompletedTask;
        });

        await _next(context);
    }
}
