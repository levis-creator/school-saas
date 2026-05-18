using Soma.Modules.Identity.Dtos.Public;

namespace Soma.Modules.Identity.Services;

public interface IOnboardingService
{
    Task<SubdomainAvailabilityDto> CheckSubdomainAsync(string subdomain, CancellationToken ct = default);

    Task<RegisterSchoolResponseDto> RegisterAsync(RegisterSchoolDto request, CancellationToken ct = default);

    Task VerifyAsync(VerifySchoolDto request, CancellationToken ct = default);
}
