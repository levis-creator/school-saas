using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IPlatformSchoolsService
{
    Task<IReadOnlyList<PlatformSchoolDto>> ListAsync(int page, int pageSize, string? search, CancellationToken ct = default);

    Task<PlatformSchoolDto?> GetAsync(Guid id, CancellationToken ct = default);

    Task SuspendAsync(Guid id, SuspendSchoolDto request, CancellationToken ct = default);

    Task ReactivateAsync(Guid id, CancellationToken ct = default);

    Task<PlatformStatsDto> GetStatsAsync(CancellationToken ct = default);

    Task<SubdomainAvailabilityDto> CheckSubdomainAsync(string subdomain, CancellationToken ct = default);

    Task<CreatePlatformSchoolResponseDto> CreateAsync(CreatePlatformSchoolDto request, CancellationToken ct = default);

    Task<ResendInviteResponseDto> ResendInviteAsync(Guid schoolId, CancellationToken ct = default);
}
