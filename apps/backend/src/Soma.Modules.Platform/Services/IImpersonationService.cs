using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IImpersonationService
{
    Task<ImpersonationTokenDto> StartAsync(StartImpersonationDto request, Guid platformUserId, CancellationToken ct = default);
}
