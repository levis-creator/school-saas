using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Modules.Identity.Services;

public interface IInvitationAcceptor
{
    Task<LoginResponseDto> AcceptAsync(AcceptInviteDto request, Guid schoolId, CancellationToken ct = default);
}
