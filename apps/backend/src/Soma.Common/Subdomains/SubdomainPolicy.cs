using System.Text.RegularExpressions;

namespace Soma.Common.Subdomains;

public enum SubdomainAvailabilityReason
{
    Available,
    InvalidFormat,
    Reserved,
    Taken,
}

// Single source of truth for subdomain rules. The self-serve onboarding flow
// and the platform-admin onboarding flow MUST agree on what counts as
// reserved or malformed, otherwise we'd silently allow operators to create
// schools the public flow would reject.
public static partial class SubdomainPolicy
{
    public static readonly IReadOnlySet<string> Reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "api", "www", "help", "app", "status",
    };

    [GeneratedRegex("^[a-z0-9-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatRegex();

    public static string Normalize(string raw) => raw.Trim().ToLowerInvariant();

    public static bool IsValidFormat(string subdomain) =>
        !string.IsNullOrWhiteSpace(subdomain) && FormatRegex().IsMatch(subdomain);

    public static bool IsReserved(string subdomain) => Reserved.Contains(subdomain);
}
