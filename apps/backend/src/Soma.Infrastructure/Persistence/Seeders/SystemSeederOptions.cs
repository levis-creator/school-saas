namespace Soma.Infrastructure.Persistence.Seeders;

public sealed class SystemSeederOptions
{
    public string DevSchoolSubdomain { get; init; } = "kilimani";
    public string DevSchoolName { get; init; } = "Kilimani Demo School";
    public string DevSchoolOwnerEmail { get; init; } = "owner@kilimani.local";
    public string DevSchoolOwnerPassword { get; init; } = "change-me-in-prod";
    public string PlatformSuperAdminEmail { get; init; } = "admin@soma.local";
    public string PlatformSuperAdminPassword { get; init; } = "change-me-in-prod";

    // Dev-tenant seeding is opt-in. Defaults to false so an accidental
    // SOMA_SEED=true in production cannot ship a demo school. The dev
    // appsettings.Development.json explicitly sets this to true.
    public bool SeedDevTenant { get; init; } = false;

    // Demo sample data (classes, students, plus teacher/student logins) on top
    // of the dev tenant. Separate from SeedDevTenant so the integration-test
    // fixtures — which construct options with only SeedDevTenant = true — get
    // the minimal school+owner tenant and are never perturbed by demo rows.
    // Only the dev appsettings turns this on.
    public bool SeedDevSampleData { get; init; } = false;

    // Known dev/placeholder passwords committed to the repo. Prod must reject
    // any of these — operators must supply real credentials via env vars
    // (Seed__PlatformSuperAdminPassword) or a secrets manager.
    private static readonly HashSet<string> KnownWeakPasswords = new(StringComparer.Ordinal)
    {
        "change-me-in-prod",
        "ChangeMe!2026",
        "Password123!"
    };

    private const string DevAdminEmail = "admin@soma.local";
    private const int MinPasswordLength = 12;

    public void EnsureSafeForProduction()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(PlatformSuperAdminEmail)
            || string.Equals(PlatformSuperAdminEmail, DevAdminEmail, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(
                $"Seed:PlatformSuperAdminEmail must be set (and not '{DevAdminEmail}'). "
                + "Provide via env var Seed__PlatformSuperAdminEmail.");
        }

        if (string.IsNullOrWhiteSpace(PlatformSuperAdminPassword))
        {
            errors.Add("Seed:PlatformSuperAdminPassword is required. Provide via env var Seed__PlatformSuperAdminPassword.");
        }
        else if (KnownWeakPasswords.Contains(PlatformSuperAdminPassword))
        {
            errors.Add("Seed:PlatformSuperAdminPassword matches a committed placeholder. Set a fresh password.");
        }
        else if (PlatformSuperAdminPassword.Length < MinPasswordLength)
        {
            errors.Add($"Seed:PlatformSuperAdminPassword must be at least {MinPasswordLength} characters.");
        }

        if (SeedDevTenant)
        {
            errors.Add("Seed:SeedDevTenant must be false outside Development.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Seeder refuses to run with unsafe configuration:\n  - "
                + string.Join("\n  - ", errors));
        }
    }
}
