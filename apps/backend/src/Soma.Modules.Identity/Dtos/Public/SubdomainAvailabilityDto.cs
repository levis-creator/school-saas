using Soma.Common.Subdomains;

namespace Soma.Modules.Identity.Dtos.Public;

public sealed record SubdomainAvailabilityDto(
    string Subdomain,
    bool Available,
    SubdomainAvailabilityReason? Reason = null);
