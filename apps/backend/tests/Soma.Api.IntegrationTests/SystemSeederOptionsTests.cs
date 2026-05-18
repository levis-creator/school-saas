using Soma.Infrastructure.Persistence.Seeders;

namespace Soma.Api.IntegrationTests;

public sealed class SystemSeederOptionsTests
{
    private static SystemSeederOptions Build(
        string email = "owner@example.com",
        string password = "a-real-secret-1234",
        bool seedDevTenant = false) => new()
    {
        PlatformSuperAdminEmail = email,
        PlatformSuperAdminPassword = password,
        SeedDevTenant = seedDevTenant
    };

    [Fact]
    public void EnsureSafeForProduction_accepts_real_credentials()
    {
        var ex = Record.Exception(() => Build().EnsureSafeForProduction());
        Assert.Null(ex);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("admin@soma.local")]
    public void EnsureSafeForProduction_rejects_missing_or_default_email(string email)
    {
        var ex = Assert.Throws<InvalidOperationException>(Build(email: email).EnsureSafeForProduction);
        Assert.Contains("PlatformSuperAdminEmail", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("change-me-in-prod")]
    [InlineData("ChangeMe!2026")]
    [InlineData("short")]
    public void EnsureSafeForProduction_rejects_missing_or_weak_password(string password)
    {
        var ex = Assert.Throws<InvalidOperationException>(Build(password: password).EnsureSafeForProduction);
        Assert.Contains("PlatformSuperAdminPassword", ex.Message);
    }

    [Fact]
    public void EnsureSafeForProduction_rejects_SeedDevTenant_true()
    {
        var ex = Assert.Throws<InvalidOperationException>(Build(seedDevTenant: true).EnsureSafeForProduction);
        Assert.Contains("SeedDevTenant", ex.Message);
    }

    [Fact]
    public void EnsureSafeForProduction_reports_all_violations_at_once()
    {
        var opts = Build(
            email: "admin@soma.local",
            password: "change-me-in-prod",
            seedDevTenant: true);
        var ex = Assert.Throws<InvalidOperationException>(opts.EnsureSafeForProduction);
        Assert.Contains("PlatformSuperAdminEmail", ex.Message);
        Assert.Contains("PlatformSuperAdminPassword", ex.Message);
        Assert.Contains("SeedDevTenant", ex.Message);
    }
}
