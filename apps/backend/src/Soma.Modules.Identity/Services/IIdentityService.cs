using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Modules.Identity.Services;

public interface IIdentityService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, Guid schoolId, CancellationToken ct = default);
    Task<LoginResponseDto> RefreshAsync(string refreshToken, Guid schoolId, CancellationToken ct = default);
    Task<LoginResponseDto> SwitchSchoolAsync(Guid userId, Guid targetSchoolId, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
}
