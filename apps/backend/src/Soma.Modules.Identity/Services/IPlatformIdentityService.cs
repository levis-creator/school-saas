using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Modules.Identity.Services;

public interface IPlatformIdentityService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
}
