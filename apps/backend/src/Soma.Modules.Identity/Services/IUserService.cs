using Soma.Common.Dtos;
using Soma.Modules.Identity.Dtos.Users;

namespace Soma.Modules.Identity.Services;

public interface IUserService
{
    Task<PaginatedResponse<UserListItemDto>> ListAsync(PaginationDto pagination, string? search, CancellationToken ct = default);

    Task<UserResponseDto?> GetAsync(Guid userId, CancellationToken ct = default);

    Task<InviteUserResponseDto> InviteAsync(InviteUserDto request, CancellationToken ct = default);

    Task<UserResponseDto> UpdateAsync(Guid userId, UpdateUserDto request, CancellationToken ct = default);

    Task<UserResponseDto> AssignRoleAsync(Guid userId, AssignRoleDto request, CancellationToken ct = default);

    Task DeactivateAsync(Guid userId, CancellationToken ct = default);
}
