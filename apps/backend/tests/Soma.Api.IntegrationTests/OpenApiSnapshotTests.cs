using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Soma.Api.IntegrationTests.Fixtures;

namespace Soma.Api.IntegrationTests;

// Refreshes apps/backend/openapi/v1.json from the live OpenAPI document each
// run, so the on-disk snapshot used by Nuxt's client codegen stays in sync
// with whatever controllers are registered. Also asserts that a handful of
// known endpoints are present — that catches accidental controller deletion.
[Collection("Soma")]
public sealed class OpenApiSnapshotTests
{
    private readonly SomaWebFactory _factory;

    public OpenApiSnapshotTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
    }

    [Fact]
    public async Task OpenApi_snapshot_refreshes_to_disk_and_covers_known_endpoints()
    {
        // Spec is only mapped in Development; the WebApplicationFactory runs
        // under "Testing" by default, so create a dev-flavoured client.
        using var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Development"))
            .CreateDefaultClient(new Uri("http://kilimani.lvh.me:5000"));

        var resp = await client.GetAsync("/openapi/v1.json");
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadAsStringAsync();

        // The integration-test factory mounts TestSecuredController under /test/*
        // to exercise policy attributes. Those routes must not leak into the
        // public spec, so we strip them before writing the on-disk snapshot.
        using var doc = JsonDocument.Parse(json);
        var filtered = StripTestPaths(doc.RootElement);
        var pretty = JsonSerializer.Serialize(filtered,
            new JsonSerializerOptions { WriteIndented = true });

        var snapshotPath = ResolveSnapshotPath();
        Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath)!);
        await File.WriteAllTextAsync(snapshotPath, pretty);

        // Sanity-check: a representative endpoint from every phase must appear.
        // If a controller gets accidentally removed, this fails loudly.
        var paths = doc.RootElement.GetProperty("paths");
        string[] required =
        [
            "/auth/login",
            "/students",
            "/fees/structures",
            "/exams",
            "/attendance",
            "/timetable/slots",
            "/sms/send",
            "/billing/subscription",
            "/platform/schools",
            "/platform/schools/check-subdomain",
            "/platform/schools/{id}/resend-invite",
            "/platform/schools/{schoolId}/subscription",
            "/platform/invoices",
            "/platform/invoices/{id}/mark-paid",
            "/platform/invoices/{id}/void",
            "/analytics/dashboard",
        ];
        foreach (var p in required)
        {
            Assert.True(paths.TryGetProperty(p, out _),
                $"OpenAPI document is missing path {p} — did a controller get removed?");
        }
    }

    private static object StripTestPaths(JsonElement root)
    {
        // Re-shape the root object, swapping `paths` for a filtered copy.
        var dict = new Dictionary<string, object?>();
        foreach (var prop in root.EnumerateObject())
        {
            if (prop.NameEquals("paths"))
            {
                var paths = new Dictionary<string, JsonElement>();
                foreach (var pathProp in prop.Value.EnumerateObject())
                {
                    if (!pathProp.Name.StartsWith("/test/", StringComparison.Ordinal))
                    {
                        paths[pathProp.Name] = pathProp.Value;
                    }
                }
                dict[prop.Name] = paths;
            }
            else
            {
                dict[prop.Name] = prop.Value;
            }
        }
        return dict;
    }

    private static string ResolveSnapshotPath([CallerFilePath] string? sourceFile = null)
    {
        // sourceFile = .../apps/backend/tests/Soma.Api.IntegrationTests/OpenApiSnapshotTests.cs
        // snapshot   = .../apps/backend/openapi/v1.json
        var testsDir = Path.GetDirectoryName(sourceFile)!;
        var backendDir = Path.GetFullPath(Path.Combine(testsDir, "..", ".."));
        return Path.Combine(backendDir, "openapi", "v1.json");
    }
}
