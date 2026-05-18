namespace Soma.Common.Tenancy;

public sealed class TenancyOptions
{
    public string BaseDomain { get; init; } = "soma.co.ke";

    public IReadOnlyList<string> ReservedSubdomains { get; init; } =
        ["admin", "api", "www", "help", "app", "status"];

    public int CacheMinutes { get; init; } = 5;
}
