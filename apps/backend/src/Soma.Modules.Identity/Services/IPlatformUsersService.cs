using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.PlatformUsers;

namespace Soma.Modules.Identity.Services;

public interface IPlatformUsersService
{
    Task<PaginatedResponse<PlatformUserListItemDto>> ListAsync(
        PaginationDto pagination,
        string? search,
        CancellationToken ct = default);

    Task<PlatformUserResponseDto> CreateAsync(
        CreatePlatformUserDto request,
        Guid actingUserId,
        CancellationToken ct = default);

    Task DeactivateAsync(
        Guid platformUserId,
        Guid actingUserId,
        CancellationToken ct = default);
}
